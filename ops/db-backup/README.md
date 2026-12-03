# Database backup

Manual Node script that dumps the Supabase database to plain SQL files in `snapshots/` at the repo root (git-ignored). Backup only; restoring production data into another database is not supported.

## Setup (once)
```bash
cd ops/db-backup
npm install
cp .env.example .env.local   # git-ignored; fill in the connection string
```
Connection string: Supabase Dashboard > **Project Settings > Database > Connection string > URI**, format `postgresql://postgres.<project-ref>:<password>@<region>.pooler.supabase.com:5432/postgres`.

## Run
Run from `ops/db-backup/` (the script reads `.env.local` from the current directory).
```bash
node backup-db.js                          # SUPABASE_PROD_CONNECTION_STRING (or SUPABASE_CONNECTION_STRING)
node backup-db.js "postgresql://..."       # explicit connection string
```
Without any connection string it prints usage and exits with code 1.

## Output
| File | Contents |
|---|---|
| `degiro_snapshot.sql` | `degiro` schema: tables + data |
| `mortgage_snapshot.sql` | `mortgage` schema: tables + data |
| `investments_snapshot.sql` | `investments` schema: tables + data |
| `full_backup.sql` | every non-system schema, incl. Supabase's own |

Each run **overwrites** these files; copy them elsewhere to keep older versions. Tables are recreated from column definitions only (no keys, indexes or constraints), so a snapshot is a data copy, not a schema migration.

## Security
Snapshots and `.env.local` contain production data and credentials: never commit or share them, and never use them as test data (synthetic data only, see `AGENTS.md`).

## Troubleshooting
- **`ECONNREFUSED` / `no pg_hba.conf entry`:** wrong connection string, or a new project is not ready yet (wait ~30 s).
- **Empty snapshot:** the schema has no tables (migrations not run) or the user lacks read permission.
