# Database backup

`backup-db.ps1` dumps the `degiro`, `investments` and `mortgage` schemas into one `pg_dump` file in custom format. The file holds tables, data, keys, indexes, sequences and the EF migration history, so it can be restored as is. Invoices has no database. Supabase's own schemas are not included.

Requirements: PowerShell 7 and Docker. `pg_dump` and `pg_restore` run in a `postgres:17-alpine` container, so no Postgres client install is needed.

## Back up
Connection string: in the Supabase Dashboard, open **Project Settings > Database > Connection string**, choose **Session pooler** and copy the URI: `postgresql://postgres.<project-ref>:<password>@<region>.pooler.supabase.com:5432/postgres`. The transaction pooler (port 6543) does not work with `pg_dump`.

```powershell
$env:DB_BACKUP_CONNECTION_STRING = '<URI>'    # or pass -ConnectionString '<URI>'
./ops/db-backup/backup-db.ps1                  # writes to .local/snapshots/ at the repo root (git-ignored)
./ops/db-backup/backup-db.ps1 -OutputDirectory D:\backups
```

Each run writes a new file named `waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump` (UTC) and prints its path. Nothing is overwritten. The connection string reaches the container as an environment variable and is never printed. If `pg_dump` fails, the script deletes the partial file and exits with an error.

## Monthly backup to Google Drive
`.github/workflows/db-backup.yml` runs on the 1st of each month at 02:00 UTC, and on demand (**Actions > Monthly DB backup > Run workflow**). It runs `backup-db.ps1` on the runner, then `upload-backup.ps1`. That script uploads the file to a private Drive folder and then moves every `waaccount-backup-*.dump` there except the newest 12 to the Drive trash, where it can be restored for 30 days. Other files in the folder are never touched. The dump never becomes a GitHub artifact and is never printed. If any step fails, the run fails and GitHub sends its failure email. Cleanup runs only after a successful upload.

Why it works this way: the repo is going public (#65), so a dump must never become a workflow artifact or appear in a log; this replaced the original plan of weekly GitHub artifacts. Files are not encrypted because the folder is private and the data is not that sensitive. Cleanup matches only `waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump`, so keep that name if you change the scripts.

Setup in the repo's `PROD` environment:
- Secret `DB_BACKUP_CONNECTION_STRING`: the session pooler URI from **Back up** above.
- Variable `DB_BACKUP_FOLDER_ID`: the ID at the end of the folder's Drive URL (`https://drive.google.com/drive/folders/<id>`).
- Secrets `GOOGLE_OAUTH_CLIENT_ID`, `GOOGLE_OAUTH_CLIENT_SECRET` and `GOOGLE_OAUTH_REFRESH_TOKEN` already exist for the API. The account behind the token must be able to write to the folder.

`upload-backup.ps1` also works by hand: set the same names as environment variables and pass `-FilePath`.

## Restore
Restore into a target you pick: a Postgres server of version 17 or newer, with a database that doesn't contain these schemas yet. An older server stops at `SET transaction_timeout`. Never restore production data into the local stack or the test database (synthetic data only, see `AGENTS.md`).

1. Get the dump file: from a local run, or download it from the Drive backup folder (older ones may still be in the Drive trash).
2. Optional: start a temporary target and drop it when you are done (`docker rm -f waaccount-restore`):
   ```powershell
   docker run -d --name waaccount-restore -e POSTGRES_PASSWORD=<password> -e POSTGRES_DB=restore -p 5434:5432 postgres:17-alpine
   ```
3. Restore. Use `host.docker.internal` for a server on your machine; `--no-owner --no-privileges` skips Supabase's roles:
   ```powershell
   $dump = Get-Item <path-to-file>.dump
   docker run --rm --add-host=host.docker.internal:host-gateway -v "$($dump.DirectoryName):/backup" postgres:17-alpine `
       pg_restore --dbname='postgresql://postgres:<password>@host.docker.internal:5434/restore' `
       --no-owner --no-privileges --exit-on-error "/backup/$($dump.Name)"
   ```
4. Check: compare the row counts of a few tables with the source. To see the contents without restoring, run `pg_restore --list` on the file.

To replace the schemas in a target that already contains them, add `--clean --if-exists`. This drops their current contents first.

## Security
Dump files hold production data, and the connection string holds a password. Never commit or share either one, and never use a dump as test data.

## Troubleshooting
- **`password authentication failed` or `could not translate host name`:** the connection string is wrong. Supabase pooler user names have the form `postgres.<project-ref>`.
- **`server version mismatch`:** the server is newer than 17. Change `$Image` in the script and the version in the restore steps.
- **`invalid_grant` in the upload step:** the Google refresh token expired or was revoked. Get a new one with `ops/google-oauth` and update `GOOGLE_OAUTH_REFRESH_TOKEN`. This also affects the API.
- **`404 File not found` for the folder:** `DB_BACKUP_FOLDER_ID` is wrong, or the token's account cannot see the folder.
