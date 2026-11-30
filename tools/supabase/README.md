# Supabase Database Management Tools

Tools for managing Supabase database snapshots. Enables easy creation and restoration of backups.

## 📋 Contents

- `backup-db.js` - Creates database snapshots
- `restore-db.js` - Restores snapshots to target database
- `README.md` - This documentation

## 🚀 Quick Start

### 1. Install dependencies (one-time)

```bash
cd tools/supabase
npm install
```

### 2. Set up environment variables

Create `.env.local` file (copy from `.env.example`):

```bash
# .env.local
SUPABASE_PROD_CONNECTION_STRING=postgresql://postgres.xxxxx:password@host:port/postgres
SUPABASE_TEST_CONNECTION_STRING=postgresql://postgres.yyyyy:password@host:port/postgres
```

### 3. Create a backup (uses SUPABASE_PROD_CONNECTION_STRING)

```bash
node backup-db.js
```

Or override with explicit connection string:

```bash
node backup-db.js "postgresql://user:password@host:port/database"
```

### 4. Restore a backup (uses SUPABASE_TEST_CONNECTION_STRING)

```bash
node restore-db.js
```

Specify which snapshot to restore:

```bash
node restore-db.js full_backup.sql
```

Or override connection string:

```bash
node restore-db.js "postgresql://user:password@host:port/database" full_backup.sql
```

Examples:

```bash
# Use .env.local for both (default)
node restore-db.js

# Restore specific schema using .env.local
node restore-db.js degiro_snapshot.sql

# Override connection string
node restore-db.js "postgresql://..." full_backup.sql
```

## 📊 What gets backed up?

### Schema snapshots (individual files)

| Schema | File | Contents |
|--------|------|----------|
| **Degiro** | `degiro_snapshot.sql` | Degiro investment platform data |
| **Mortgage** | `mortgage_snapshot.sql` | Mortgage loan data |
| **Investments** | `investments_snapshot.sql` | General investment data |

### Full backup

| File | Contents |
|------|----------|
| `full_backup.sql` | All schemas and data + Supabase system tables |

## 💡 Common scenarios

### Scenario 1: Local testing with production data

```bash
# 1. Create .env.local with your connection strings
# 2. Backup production
node backup-db.js

# 3. Create new Supabase project
# In Supabase UI → New Project

# 4. Update SUPABASE_TEST_CONNECTION_STRING in .env.local to new project
# 5. Restore backup to new project
node restore-db.js

# ✅ New project has production data
```

### Scenario 2: Reset test database

```bash
# Something broke in tests?
node restore-db.js

# ✅ Database is restored to clean state from snapshot
```

### Scenario 3: Backup only specific schema

```bash
# Create backup (creates degiro_snapshot.sql, etc.)
node backup-db.js

# Later, restore only degiro schema
node restore-db.js degiro_snapshot.sql
```

## 🔑 Where to find Connection String?

### In Supabase Dashboard

1. Go to **Project Settings** (⚙️ icon)
2. Click **Database** in left menu
3. Scroll to **Connection string**
4. Select **URI** tab
5. Copy entire content

Format:
```
postgresql://postgres.xxxxx:password@aws-1-eu-west-1.pooler.supabase.com:5432/postgres
```

### Connection string components

- `postgres.xxxxx` - Your username
- `password` - Database password
- `aws-1-eu-west-1.pooler.supabase.com` - Host
- `5432` - Port (standard PostgreSQL)
- `postgres` - Default database

## 📁 Where are snapshots stored?

Snapshots are saved to:
```
project-root/
└── snapshots/
    ├── degiro_snapshot.sql
    ├── mortgage_snapshot.sql
    ├── investments_snapshot.sql
    └── full_backup.sql
```

## ⚠️ Important notes

### Security

- **Do not commit** `.env.local` - it's git-ignored
- **Do not share** `.env.local` files containing credentials
- **Do not commit** snapshot files with production data
- Treat connection strings like passwords

### Setup (.env.local)

Create `.env.local` from `.env.example`:

```bash
# .env.local
SUPABASE_PROD_CONNECTION_STRING=postgresql://postgres.xxxxx:password@aws-1-eu-west-1.pooler.supabase.com:5432/postgres
SUPABASE_TEST_CONNECTION_STRING=postgresql://postgres.yyyyy:password@aws-1-eu-west-1.pooler.supabase.com:5432/postgres
```

Then use commands without parameters:

```bash
# Uses SUPABASE_PROD_CONNECTION_STRING automatically
node backup-db.js

# Uses SUPABASE_TEST_CONNECTION_STRING automatically
node restore-db.js full_backup.sql
```

### Backup sizes

Approximate sizes (depends on data):

- `degiro_snapshot.sql` - ~784 KB
- `mortgage_snapshot.sql` - ~201 KB
- `investments_snapshot.sql` - ~4 KB
- `full_backup.sql` - ~2.1 MB

## 🔄 Automation

### Cron backups (Linux/Mac)

```bash
# Daily at 2:00 AM
0 2 * * * cd /path/to/WaAccount/tools/supabase && node backup-db.js "$SUPABASE_CONNECTION_STRING" >> backup.log 2>&1
```

### GitHub Actions

```yaml
# .github/workflows/backup-database.yml
name: Backup Supabase

on:
  schedule:
    - cron: '0 2 * * *'  # Daily at 2:00 AM

jobs:
  backup:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup Node
        uses: actions/setup-node@v3
        with:
          node-version: '18'
      
      - name: Install dependencies
        run: cd tools/supabase && npm install
      
      - name: Backup database
        run: cd tools/supabase && node backup-db.js "${{ secrets.SUPABASE_CONNECTION_STRING }}"
      
      - name: Upload to artifact
        uses: actions/upload-artifact@v3
        with:
          name: database-backups
          path: snapshots/
          retention-days: 30
```

## 🐛 Troubleshooting

### Error: "Connection refused"

```
❌ Error: connect ECONNREFUSED 127.0.0.1:5432
```

**Solution:**
- Verify connection string is correct
- Ensure database server is accessible
- Check password and permissions

### Error: "Cannot connect"

```
❌ Error: no pg_hba.conf entry for host
```

**Solution:**
- Check active connection in Supabase Dashboard
- Wait 30 seconds after creating new project
- Try connecting manually with DBeaver

### Snapshot is empty (0 KB)

**Causes:**
- Database is empty (no tables)
- Schema doesn't exist
- Missing read permissions

**Solution:**
- Check if migrations were run
- Verify database user permissions

### Error on restore: "table already exists"

Snapshots use `CREATE TABLE IF NOT EXISTS` by default, which should work. If you get an error:

**Solution:**
- Drop old table: `DROP TABLE schema.table CASCADE;`
- Or use a new Supabase project

## 📚 Documentation

- [Node.js pg documentation](https://node-postgres.com/)
- [Supabase documentation](https://supabase.com/docs)
- [PostgreSQL Connection Strings](https://www.postgresql.org/docs/current/libpq-connect.html#LIBPQ-CONNSTRING)

## 🤝 Support

If you encounter issues:

1. Verify connection string is correct
2. Try connecting with another tool (DBeaver, psql)
3. Check error console: `Error: [description]`
4. Ensure `pg` is installed: `npm install`

## 📝 Changelog

### v1.0

- ✅ backup-db.js script for creating snapshots
- ✅ restore-db.js script for restoring data
- ✅ Multiple schema support
- ✅ Full database backup
- ✅ Interactive restore with confirmation
- ✅ English documentation

