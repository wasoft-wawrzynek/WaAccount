# 🗄️ Supabase Database Management - Quick Start Guide

Use this guide to quickly master database snapshot management.

## ⚡ TL;DR (Quick commands)

```bash
# 1. Navigate to tools folder
cd tools/supabase

# 2. Create .env.local with your credentials (copy from .env.example)
cp .env.example .env.local
# Edit .env.local with your connection strings

# 3. Create production backup (uses SUPABASE_PROD_CONNECTION_STRING)
node backup-db.js

# 4. Restore to test database (uses SUPABASE_TEST_CONNECTION_STRING)
node restore-db.js full_backup.sql

# ✅ Done!
```

## 🎯 Specific scenarios

### Scenario A: New test project with production data

```bash
cd tools/supabase

# Step 1: Create .env.local with SUPABASE_PROD_CONNECTION_STRING
# (Backup production data - do this once)
node backup-db.js

# Step 2: Create new project in Supabase Dashboard
# (Wait ~2 minutes until it's ready)

# Step 3: Update SUPABASE_TEST_CONNECTION_STRING in .env.local
# (Use new project's connection string)

# Step 4: Restore backup to new project
node restore-db.js full_backup.sql

# Step 5: Confirm (type "yes")
# ✅ Database is now populated with production data!
```

### Scenario B: Something broke, restore to last snapshot

```bash
cd tools/supabase

# Restore last snapshot (uses .env.local)
node restore-db.js full_backup.sql

# ✅ Database restored to previous state
```

### Scenario C: Restore only specific schema (e.g., degiro)

```bash
cd tools/supabase

# Restore only degiro schema (uses .env.local)
node restore-db.js degiro_snapshot.sql
```

## 📍 Where to find connection string?

**In Supabase UI:**
1. Project → Settings (⚙️)
2. Database → Connection string
3. URI (tab)
4. Copy

Should look like:
```
postgresql://postgres.xxxxx:password@aws-1-eu-west-1.pooler.supabase.com:5432/postgres
```

## 🆘 Something not working?

### Error: "Connection refused" / "connect ECONNREFUSED"

**Solution:**
- Verify URL is correct
- Wait 30 seconds after creating new project
- Try connecting with DBeaver (database application)

### Error: "no such table"

This is OK! If import succeeds, tables will be created.

### Snapshot is very small (< 100 KB)

**Cause:** Database has no migrations or no data

**Solution:**
1. Verify you ran migrations
2. Add some test data
3. Try again

## 🔐 Security

**IMPORTANT:**
- ❌ Do not add connection strings to repository
- ❌ Do not share snapshots with data
- ✅ Create `.env.local` (it's in .gitignore)
- ✅ Store passwords in environment variables

Example `.env.local`:
```
SUPABASE_PROD_CONNECTION_STRING=postgresql://postgres.xxx:password@host/postgres
SUPABASE_TEST_CONNECTION_STRING=postgresql://postgres.yyy:password@host/postgres
```

Then use:
```bash
node backup-db.js "$SUPABASE_PROD_CONNECTION_STRING"
node restore-db.js "$SUPABASE_TEST_CONNECTION_STRING" full_backup.sql
```

## 📊 What happens under the hood?

```
backup-db.js                restore-db.js
    │                            │
    ├─→ Connect to database      ├─→ Load .sql file
    │                            │
    ├─→ Read table structure     ├─→ Connect to target database
    │   (DDL)                    │
    │                            ├─→ Execute each SQL statement
    ├─→ Fetch data (INSERTs)     │
    │                            ├─→ Wait for confirmation
    ├─→ Save to .sql file        │
    │                            └─→ ✅ Done!
    └─→ ✅ Done!

Result: snapshot.sql (~2 MB)
Format: Plain SQL (human readable!)
```

## 🚀 Advanced

### Backup with env variable

```bash
export SUPABASE_CONNECTION_STRING="postgresql://..."
node backup-db.js
```

### Using npm scripts

```bash
# In package.json we have preconfigured:
npm run backup       # Requires passing connection string
npm run backup:prod  # Uses SUPABASE_PROD_CONNECTION_STRING variable
npm run restore:test # Restores to SUPABASE_TEST_CONNECTION_STRING
```

### Automated backups (cron)

```bash
# Daily at 2:00 AM (on Linux/Mac)
0 2 * * * cd /path/to/WaAccount/tools/supabase && node backup-db.js "$SUPABASE_PROD_CONNECTION_STRING"
```

## 📚 Full documentation in:
👉 `tools/supabase/README.md`

## 🤔 FAQ

**Q: Can I restore without confirmation?**
A: No, you always need to type "yes" - it's a safety feature

**Q: How long does backup/restore take?**
A: Backup ~10 seconds, restore ~30 seconds (depends on size)

**Q: Can I restore partial data?**
A: Yes! Edit the .sql file and remove unnecessary INSERT statements

**Q: Where are snapshots?**
A: In `project-root/snapshots/` (don't commit!)

**Q: Can I have multiple backups?**
A: Yes! Old snapshot is never overwritten, always create new

---

**Questions?** Read `README.md` in this folder! 🚀
