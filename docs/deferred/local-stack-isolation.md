# Local stack reachable and changeable from outside

- **Why:** `docker-compose.yml` publishes Postgres (`postgres`/`postgres`) and Azurite on all interfaces, so the LAN (and later the cloud box) can reach them. Also, `WAACCOUNT_LOCAL_DIR` (seeder and hosts) and `Invoices__SpreadsheetId` (seeder) set by the caller still reach `dev-up`, moving or renaming the fixture and outbox. This goes against "no file or environment variable changes them" in `docs/local-development.md`.
- **Where:** `app/local-stack/docker-compose.yml:13,27` (bind to `127.0.0.1`), `app/local-stack/dev-up.ps1:145-162`
- **Size:** S · **Track:** Fix
- **Source:** 20261203-phase2-local-stack
