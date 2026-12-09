# Monthly DB backup to Google Drive, outside GitHub

- **Context:** the old Node tool recreated tables without keys, indexes or constraints and overwrote its snapshots, and the repo is going public (#65), so backups must not live in GitHub.
- **Decision:** `db-backup.yml` runs `ops/db-backup/backup-db.ps1` (`pg_dump --format=custom` of the module schemas in a `postgres:17-alpine` container) on the 1st of each month. It uploads the dump to a private Google Drive folder and keeps the newest 12 there. Files are not encrypted (private folder, data not that sensitive). Restore is a manual step in `ops/db-backup/README.md`. This replaces the spec's weekly GitHub artifact with 90-day retention (D23).
- **Consequence:** never upload a dump as a workflow artifact or print it to the log. Retention trashes only names matching `waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump`. The pinned `pg_dump` 17 fails if Supabase moves to a newer major version; then bump the image.
