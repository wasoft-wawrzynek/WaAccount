#!/usr/bin/env node

/**
 * Database Restore Script for Supabase
 * 
 * Restores database snapshots to a target database.
 * 
 * Usage:
 *   node restore-db.js                    # Uses SUPABASE_TEST_CONNECTION_STRING from .env.local
 *   node restore-db.js [connection-string] [snapshot-file]  # Override with explicit connection string
 *   node restore-db.js [connection-string]  # Interactive snapshot selection
 * 
 * Environment variables (.env.local):
 *   SUPABASE_PROD_CONNECTION_STRING     - Production database connection
 *   SUPABASE_TEST_CONNECTION_STRING     - Test database connection
 * 
 * Examples:
 *   node restore-db.js                                    # Uses TEST connection from .env.local
 *   node restore-db.js full_backup.sql                    # Uses TEST connection, restores specific file
 *   node restore-db.js "postgresql://..." full_backup.sql # Override connection string
 */

require('dotenv').config({ path: '.env.local' });
const { Client } = require('pg');
const fs = require('fs');
const path = require('path');
const readline = require('readline');

const rawArgs = process.argv.slice(2);
const optionArgs = rawArgs.filter(arg => arg.startsWith('--'));
const positionalArgs = rawArgs.filter(arg => !arg.startsWith('--'));

const hasCleanFlag = optionArgs.includes('--clean') || optionArgs.includes('--clean-schema');
const hasNoCleanFlag = optionArgs.includes('--no-clean') || optionArgs.includes('--no-clean-schema');

if (hasCleanFlag && hasNoCleanFlag) {
  console.error('❌ Error: Use either --clean (or --clean-schema) or --no-clean (or --no-clean-schema), not both.');
  process.exit(1);
}

let cleanModeOverride;
if (hasCleanFlag) {
  cleanModeOverride = true;
} else if (hasNoCleanFlag) {
  cleanModeOverride = false;
}

/**
 * Split SQL content into executable statements.
 *
 * Important: comments are removed line-by-line before splitting by semicolons.
 * This avoids dropping valid SQL when a statement chunk starts with a comment line.
 */
function parseSqlStatements(sqlContent) {
  const withoutBom = sqlContent.replace(/^\uFEFF/, '');
  const withoutCommentLines = withoutBom
    .split(/\r?\n/)
    .filter(line => !line.trimStart().startsWith('--'))
    .join('\n');

  return withoutCommentLines
    .split(';')
    .map(stmt => stmt.trim())
    .filter(stmt => stmt.length > 0);
}

/**
 * Extract schema names referenced by snapshot statements.
 */
function extractSchemas(statements) {
  const schemas = new Set();

  const patterns = [
    /CREATE\s+SCHEMA(?:\s+IF\s+NOT\s+EXISTS)?\s+"([^"]+)"/i,
    /CREATE\s+TABLE(?:\s+IF\s+NOT\s+EXISTS)?\s+"([^"]+)"\."[^"]+"/i,
    /INSERT\s+INTO\s+"([^"]+)"\."[^"]+"/i,
    /ALTER\s+TABLE\s+"([^"]+)"\."[^"]+"/i,
  ];

  for (const statement of statements) {
    for (const pattern of patterns) {
      const match = statement.match(pattern);
      if (match && match[1]) {
        schemas.add(match[1]);
      }
    }
  }

  return [...schemas].sort((a, b) => a.localeCompare(b));
}

function resolveCleanMode(snapshotPath, overrideValue) {
  if (typeof overrideValue === 'boolean') {
    return overrideValue;
  }

  const snapshotName = path.basename(snapshotPath).toLowerCase();
  return snapshotName.endsWith('_snapshot.sql');
}

// Get arguments
const firstArg = positionalArgs[0];
const secondArg = positionalArgs[1];
const snapshotDir = path.join(__dirname, '..', '..', 'snapshots');

// Determine if first arg is connection string or snapshot file
let targetConnString;
let snapshotFile;

// If first arg looks like a connection string (contains postgresql://)
if (firstArg && firstArg.includes('postgresql://')) {
  targetConnString = firstArg;
  snapshotFile = secondArg;
} else {
  // Otherwise, use env variable and first arg might be snapshot file
  targetConnString = process.env.SUPABASE_TEST_CONNECTION_STRING || process.env.SUPABASE_CONNECTION_STRING;
  snapshotFile = firstArg;
}

if (!targetConnString) {
  console.error('❌ Error: Target connection string not provided');
  console.error('\nUsage:');
  console.error('  node restore-db.js                                    # Uses .env.local');
  console.error('  node restore-db.js [snapshot-file]                    # Uses .env.local with specific file');
  console.error('  node restore-db.js [connection-string] [snapshot-file] # Override connection string');
  console.error('  node restore-db.js [snapshot-file] --clean            # Clean referenced schemas before restore');
  console.error('  node restore-db.js [snapshot-file] --no-clean         # Disable cleaning before restore');
  console.error('\nEnvironment variables in .env.local:');
  console.error('  SUPABASE_TEST_CONNECTION_STRING  (default)');
  console.error('  SUPABASE_PROD_CONNECTION_STRING');
  console.error('  SUPABASE_CONNECTION_STRING');
  console.error('\nAvailable snapshots:');
  
  if (fs.existsSync(snapshotDir)) {
    const files = fs.readdirSync(snapshotDir).filter(f => f.endsWith('.sql'));
    files.forEach(f => {
      const fullPath = path.join(snapshotDir, f);
      const stats = fs.statSync(fullPath);
      const size = stats.size > 1024 * 1024 
        ? `${(stats.size / (1024 * 1024)).toFixed(2)} MB`
        : `${(stats.size / 1024).toFixed(2)} KB`;
      console.error(`  • ${f} (${size})`);
    });
  }
  
  process.exit(1);
}

/**
 * Ask user for confirmation
 */
async function askConfirmation(message) {
  const rl = readline.createInterface({
    input: process.stdin,
    output: process.stdout
  });

  return new Promise((resolve) => {
    rl.question(message + ' (yes/no): ', (answer) => {
      rl.close();
      resolve(answer.toLowerCase() === 'yes' || answer.toLowerCase() === 'y');
    });
  });
}

/**
 * Parse database info from connection string
 */
function parseConnectionString(connString) {
  try {
    const url = new URL(connString.replace(/^postgresql:/, 'http:'));
    return {
      user: decodeURIComponent(url.username),
      password: decodeURIComponent(url.password),
      host: url.hostname,
      port: url.port || '5432',
      database: url.pathname.slice(1) || 'postgres'
    };
  } catch (error) {
    throw new Error('Invalid connection string format');
  }
}

/**
 * Get list of available snapshots
 */
function getAvailableSnapshots() {
  if (!fs.existsSync(snapshotDir)) {
    return [];
  }
  return fs.readdirSync(snapshotDir)
    .filter(f => f.endsWith('.sql'))
    .map(f => ({ name: f, path: path.join(snapshotDir, f) }));
}

/**
 * Restore database from snapshot
 */
async function restoreSnapshot(targetConnString, snapshotPath, options = {}) {
  const client = new Client({ connectionString: targetConnString });
  
  try {
    // Read snapshot file
    if (!fs.existsSync(snapshotPath)) {
      throw new Error(`Snapshot file not found: ${snapshotPath}`);
    }
    
    const snapshotContent = fs.readFileSync(snapshotPath, 'utf-8');
    console.log(`📖 Loaded snapshot: ${path.basename(snapshotPath)}`);
    console.log(`📏 Size: ${(snapshotContent.length / 1024).toFixed(2)} KB\n`);
    
    // Connect to database
    await client.connect();
    console.log('✅ Connected to target database\n');
    
    // Parse and execute SQL statements
    const allStatements = parseSqlStatements(snapshotContent);
    const schemasInSnapshot = extractSchemas(allStatements);

    if (options.cleanSchemas && schemasInSnapshot.length > 0) {
      console.log('🧹 Cleaning schemas referenced by snapshot...');

      for (const schema of schemasInSnapshot) {
        await client.query(`DROP SCHEMA IF EXISTS "${schema}" CASCADE`);
        await client.query(`CREATE SCHEMA IF NOT EXISTS "${schema}"`);
        console.log(`   ✓ Reset schema "${schema}"`);
      }

      console.log();
    } else if (schemasInSnapshot.length > 0) {
      console.log('🔧 Ensuring schemas referenced by snapshot exist...');

      for (const schema of schemasInSnapshot) {
        await client.query(`CREATE SCHEMA IF NOT EXISTS "${schema}"`);
        console.log(`   ✓ Schema "${schema}" created/verified`);
      }

      console.log();
    }
    
    // Separate CREATE SCHEMA statements - execute them first!
    const createSchemaStatements = allStatements.filter(stmt => 
      stmt.toUpperCase().startsWith('CREATE SCHEMA')
    );
    const otherStatements = allStatements.filter(stmt => 
      !stmt.toUpperCase().startsWith('CREATE SCHEMA')
    );
    
    // Combine: schemas first, then everything else
    const statements = [...createSchemaStatements, ...otherStatements];
    
    console.log(`📝 Found ${statements.length} SQL statements to execute`);
    console.log(`   (${createSchemaStatements.length} schema creations, ${otherStatements.length} other)\n`);
    
    let successCount = 0;
    let errorCount = 0;
    
    for (let i = 0; i < statements.length; i++) {
      try {
        await client.query(statements[i]);
        successCount++;
        
        // Show progress every 100 statements
        if ((i + 1) % 100 === 0) {
          console.log(`  ⏳ Processed ${i + 1}/${statements.length} statements...`);
        }
      } catch (error) {
        errorCount++;
        console.error(`\n❌ Error at statement ${i + 1}:`);
        console.error(`   ${statements[i].substring(0, 100)}...`);
        console.error(`   Error: ${error.message}\n`);
        
        // Continue on error to restore as much as possible
        // Uncomment to stop on first error:
        // throw error;
      }
    }
    
    console.log(`\n═══════════════════════════════════════════════════════════`);
    console.log(`✅ Restore completed!`);
    console.log(`   Successfully executed: ${successCount} statements`);
    if (errorCount > 0) {
      console.log(`   ⚠️  Errors encountered: ${errorCount} statements`);
    }
    console.log(`═══════════════════════════════════════════════════════════\n`);
    
  } catch (error) {
    console.error('\n❌ Restore failed:', error.message);
    throw error;
  } finally {
    await client.end();
  }
}

/**
 * Main function
 */
async function main() {
  console.log('═══════════════════════════════════════════════════════════');
  console.log('🗄️  Database Restore Tool');
  console.log('═══════════════════════════════════════════════════════════\n');
  
  try {
    // Show connection info
    const dbInfo = parseConnectionString(targetConnString);
    console.log('🎯 Target Database:');
    console.log(`   Host: ${dbInfo.host}`);
    console.log(`   Port: ${dbInfo.port}`);
    console.log(`   Database: ${dbInfo.database}`);
    console.log(`   User: ${dbInfo.user}\n`);
    
    // Determine which snapshot to use
    let snapshotPath;
    
    if (snapshotFile) {
      snapshotPath = path.isAbsolute(snapshotFile) 
        ? snapshotFile 
        : path.join(snapshotDir, snapshotFile);
    } else {
      // Interactive selection
      const snapshots = getAvailableSnapshots();
      
      if (snapshots.length === 0) {
        console.error('❌ No snapshots found in:', snapshotDir);
        process.exit(1);
      }
      
      if (snapshots.length === 1) {
        console.log('Found 1 snapshot:');
        snapshotPath = snapshots[0].path;
      } else {
        console.log('Available snapshots:');
        snapshots.forEach((snap, i) => {
          const stats = fs.statSync(snap.path);
          const size = stats.size > 1024 * 1024 
            ? `${(stats.size / (1024 * 1024)).toFixed(2)} MB`
            : `${(stats.size / 1024).toFixed(2)} KB`;
          console.log(`  ${i + 1}. ${snap.name} (${size})`);
        });
        
        // For now, default to full_backup if available, otherwise first
        const fullBackup = snapshots.find(s => s.name === 'full_backup.sql');
        snapshotPath = fullBackup ? fullBackup.path : snapshots[0].path;
        console.log(`\n✓ Using: ${path.basename(snapshotPath)}\n`);
      }
    }
    
    const cleanSchemas = resolveCleanMode(snapshotPath, cleanModeOverride);
    console.log(`🧪 Restore mode: ${cleanSchemas ? 'clean schemas before restore' : 'append/merge (no pre-clean)'}\n`);

    // Ask for confirmation
    const confirmed = await askConfirmation(
      `⚠️  This will overwrite data in database "${dbInfo.database}". Continue?`
    );
    
    if (!confirmed) {
      console.log('❌ Cancelled by user');
      process.exit(0);
    }
    
    console.log();
    
    // Restore database
    await restoreSnapshot(targetConnString, snapshotPath, { cleanSchemas });
    
  } catch (error) {
    console.error('❌ Error:', error.message);
    process.exit(1);
  }
}

main();
