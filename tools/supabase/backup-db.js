#!/usr/bin/env node

/**
 * Database Backup Script for Supabase
 * 
 * Creates individual schema snapshots and a full database backup.
 * 
 * Usage:
 *   node backup-db.js                    # Uses SUPABASE_PROD_CONNECTION_STRING from .env.local
 *   node backup-db.js [connection-string]  # Override with explicit connection string
 * 
 * Environment variables (.env.local):
 *   SUPABASE_PROD_CONNECTION_STRING     - Production database connection
 *   SUPABASE_TEST_CONNECTION_STRING     - Test database connection
 */

require('dotenv').config({ path: '.env.local' });
const { Client } = require('pg');
const fs = require('fs');
const path = require('path');

// Configuration
const schemas = ['degiro', 'mortgage', 'investments'];
const snapshotDir = path.join(__dirname, '..', '..', 'snapshots');
const timestamp = new Date().toISOString().replace(/[:.]/g, '-').slice(0, -5);

// Get connection string from args, env, or show error
const connString = process.argv[2] || process.env.SUPABASE_PROD_CONNECTION_STRING || process.env.SUPABASE_CONNECTION_STRING;

if (!connString) {
  console.error('❌ Error: Connection string not provided');
  console.error('\nUsage:');
  console.error('  node backup-db.js                    # Uses .env.local');
  console.error('  node backup-db.js "postgresql://..."   # Override with explicit connection string');
  console.error('\nEnvironment variables in .env.local:');
  console.error('  SUPABASE_PROD_CONNECTION_STRING');
  console.error('  SUPABASE_TEST_CONNECTION_STRING');
  console.error('  SUPABASE_CONNECTION_STRING');
  process.exit(1);
}

// Ensure snapshots directory exists
if (!fs.existsSync(snapshotDir)) {
  fs.mkdirSync(snapshotDir, { recursive: true });
}

/**
 * Convert JS value to SQL literal.
 */
function toSqlLiteral(val) {
  if (val === null || val === undefined) {
    return 'NULL';
  }

  if (typeof val === 'string') {
    return `'${val.replace(/'/g, "''")}'`;
  }

  if (typeof val === 'boolean') {
    return val ? 'true' : 'false';
  }

  if (typeof val === 'number') {
    if (Number.isNaN(val)) {
      return `'NaN'`;
    }

    if (!Number.isFinite(val)) {
      return val > 0 ? `'Infinity'` : `'-Infinity'`;
    }

    return String(val);
  }

  if (val instanceof Date) {
    return `'${val.toISOString()}'`;
  }

  if (typeof val === 'object') {
    return `'${JSON.stringify(val).replace(/'/g, "''")}'`;
  }

  return String(val);
}

/**
 * Backup a single schema
 */
async function backupSchema(schemaName) {
  const client = new Client({ connectionString: connString });
  
  try {
    await client.connect();
    console.log(`\n📦 Backing up schema: ${schemaName}`);
    
    // Get all tables in schema
    const tablesResult = await client.query(`
      SELECT table_name 
      FROM information_schema.tables 
      WHERE table_schema = $1 
      ORDER BY table_name
    `, [schemaName]);
    
    const tables = tablesResult.rows.map(r => r.table_name);
    if (tables.length === 0) {
      console.log(`  ⚠️  No tables found in schema ${schemaName}`);
      return;
    }
    
    console.log(`  Found ${tables.length} tables: ${tables.join(', ')}`);
    
    // Build backup - IMPORTANT: Create schema FIRST, before any tables
    let backup = `-- Backup of schema: ${schemaName}\n`;
    backup += `-- Generated: ${new Date().toISOString()}\n`;
    backup += `-- This file contains schema definition and data\n\n`;
    
    // Create schema FIRST (not IF NOT EXISTS to be safe)
    backup += `-- Create schema if it doesn't exist\n`;
    backup += `CREATE SCHEMA IF NOT EXISTS "${schemaName}";\n\n`;
    
    // Backup each table
    for (const table of tables) {
      // Get table structure
      const columnsResult = await client.query(`
        SELECT column_name, data_type, is_nullable, column_default
        FROM information_schema.columns
        WHERE table_schema = $1 AND table_name = $2
        ORDER BY ordinal_position
      `, [schemaName, table]);
      
      const columns = columnsResult.rows;
      if (columns.length === 0) continue;
      
      // Build CREATE TABLE statement
      const columnDefs = columns.map(col => {
        let def = `"${col.column_name}" ${col.data_type}`;
        if (col.column_default) def += ` DEFAULT ${col.column_default}`;
        if (col.is_nullable === 'NO') def += ' NOT NULL';
        return def;
      }).join(',\n  ');
      
      backup += `CREATE TABLE IF NOT EXISTS "${schemaName}"."${table}" (\n  ${columnDefs}\n);\n\n`;
      
      // Dump data
      const dataResult = await client.query(`SELECT * FROM "${schemaName}"."${table}"`);
      
      if (dataResult.rows.length > 0) {
        const columnNames = columns.map(c => c.column_name);
        const columnsStr = columnNames.map(c => `"${c}"`).join(', ');
        
        backup += `-- Insert ${dataResult.rows.length} rows into ${table}\n`;
        
        for (const row of dataResult.rows) {
          const values = columnNames.map(col => toSqlLiteral(row[col])).join(', ');
          
          backup += `INSERT INTO "${schemaName}"."${table}" (${columnsStr}) VALUES (${values});\n`;
        }
        backup += '\n';
      }
    }
    
    // Write to file
    const filename = `${schemaName}_snapshot.sql`;
    const filepath = path.join(snapshotDir, filename);
    fs.writeFileSync(filepath, backup);
    
    const sizeKB = (backup.length / 1024).toFixed(2);
    console.log(`✅ Saved: ${filename} (${sizeKB} KB)`);
    
  } catch (error) {
    console.error(`❌ Error backing up schema ${schemaName}:`, error.message);
    throw error;
  } finally {
    await client.end();
  }
}

/**
 * Create full database backup
 */
async function backupFull() {
  const client = new Client({ connectionString: connString });
  
  try {
    await client.connect();
    console.log(`\n📦 Creating full database backup`);
    
    // Get all user-defined schemas (exclude system schemas)
    const schemasResult = await client.query(`
      SELECT schema_name 
      FROM information_schema.schemata 
      WHERE schema_name NOT LIKE 'pg_%' 
        AND schema_name != 'information_schema'
      ORDER BY schema_name
    `);
    
    const schemaList = schemasResult.rows.map(r => r.schema_name);
    console.log(`  Found ${schemaList.length} schemas to backup`);
    
    let fullBackup = `-- Full Database Backup\n`;
    fullBackup += `-- Generated: ${new Date().toISOString()}\n`;
    fullBackup += `-- Includes all schemas and data\n\n`;
    
    // First, create all schemas upfront
    fullBackup += `-- ============================================\n`;
    fullBackup += `-- CREATE ALL SCHEMAS\n`;
    fullBackup += `-- ============================================\n\n`;
    
    for (const schemaName of schemaList) {
      fullBackup += `CREATE SCHEMA IF NOT EXISTS "${schemaName}";\n`;
    }
    
    fullBackup += `\n`;
    
    // Then, create tables and insert data
    for (const schemaName of schemaList) {
      const tablesResult = await client.query(`
        SELECT table_name 
        FROM information_schema.tables 
        WHERE table_schema = $1 
        ORDER BY table_name
      `, [schemaName]);
      
      const tables = tablesResult.rows.map(r => r.table_name);
      if (tables.length === 0) continue;
      
      console.log(`  Processing schema: ${schemaName} (${tables.length} tables)`);
      
      fullBackup += `\n-- ============================================\n`;
      fullBackup += `-- Schema: ${schemaName}\n`;
      fullBackup += `-- ============================================\n\n`;
      
      for (const table of tables) {
        const columnsResult = await client.query(`
          SELECT column_name, data_type, is_nullable, column_default
          FROM information_schema.columns
          WHERE table_schema = $1 AND table_name = $2
          ORDER BY ordinal_position
        `, [schemaName, table]);
        
        const columns = columnsResult.rows;
        if (columns.length === 0) continue;
        
        const columnDefs = columns.map(col => {
          let def = `"${col.column_name}" ${col.data_type}`;
          if (col.column_default) def += ` DEFAULT ${col.column_default}`;
          if (col.is_nullable === 'NO') def += ' NOT NULL';
          return def;
        }).join(',\n  ');
        
        fullBackup += `CREATE TABLE IF NOT EXISTS "${schemaName}"."${table}" (\n  ${columnDefs}\n);\n\n`;
        
        const dataResult = await client.query(`SELECT * FROM "${schemaName}"."${table}"`);
        if (dataResult.rows.length > 0) {
          const columnNames = columns.map(c => c.column_name);
          const columnsStr = columnNames.map(c => `"${c}"`).join(', ');
          
          for (const row of dataResult.rows) {
            const values = columnNames.map(col => toSqlLiteral(row[col])).join(', ');
            
            fullBackup += `INSERT INTO "${schemaName}"."${table}" (${columnsStr}) VALUES (${values});\n`;
          }
        }
      }
    }
    
    const filename = 'full_backup.sql';
    const filepath = path.join(snapshotDir, filename);
    fs.writeFileSync(filepath, fullBackup);
    
    const sizeMB = (fullBackup.length / (1024 * 1024)).toFixed(2);
    console.log(`✅ Saved: ${filename} (${sizeMB} MB)`);
    
  } catch (error) {
    console.error(`❌ Error creating full backup:`, error.message);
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
  console.log('🗄️  Database Backup Tool');
  console.log('═══════════════════════════════════════════════════════════');
  console.log(`Snapshot directory: ${snapshotDir}\n`);
  
  try {
    // Backup individual schemas
    for (const schema of schemas) {
      await backupSchema(schema);
    }
    
    // Full backup
    await backupFull();
    
    console.log('\n═══════════════════════════════════════════════════════════');
    console.log('✅ All backups completed successfully!\n');
    console.log('📁 Files created:');
    const files = fs.readdirSync(snapshotDir).filter(f => f.endsWith('.sql'));
    files.forEach(f => {
      const fullPath = path.join(snapshotDir, f);
      const stats = fs.statSync(fullPath);
      const size = stats.size > 1024 * 1024 
        ? `${(stats.size / (1024 * 1024)).toFixed(2)} MB`
        : `${(stats.size / 1024).toFixed(2)} KB`;
      console.log(`  • ${f} (${size})`);
    });
    console.log('═══════════════════════════════════════════════════════════\n');
    
  } catch (error) {
    console.error('\n❌ Backup failed:', error.message);
    process.exit(1);
  }
}

main();
