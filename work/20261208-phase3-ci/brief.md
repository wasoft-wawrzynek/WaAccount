# Brief: Phase 3 – CI

- **Goal:** PRs to `main` are checked automatically (backend incl. real-Postgres tests, frontend, end-to-end smoke, thread hygiene), and production data is backed up monthly to a restorable file outside GitHub.
- **Feeling:** "How about storing the back-ups in a location that is inaccessible to Github? … Run the backup once per month. Then keep the last 12 monthly files." · "Run the test as you recommended, but create a separate pipeline that runs the playwright as well."
- **Audience:** the owner (PR checks, failure emails, manual restore) and agents (CI results, local hygiene check).
- **Non-goals:** branch protection or required checks (#65; the private repo returns 403); a TEST environment (#66); a restore script or restore into the test database; upgrading the deploy workflows beyond Node 22; backups as GitHub artifacts.
- **Source:** spec §11 Phase 3 and the open challenges in the parent thread's `state.md`; grill on 2026-12-08.

## Decisions from the grill
- Backup = `pg_dump` (custom format) of the `degiro`, `investments` and `mortgage` schemas only, uploaded unencrypted to a private Google Drive folder from config; monthly; the newest 12 files are kept. `backup-db.js` is retired; the manual tool becomes a pwsh script.
- `ops/db-backup/README.md` gets short manual restore steps (download → `pg_restore` into a target the owner picks).
- Frontend PR check: lint, test, build. A separate PR pipeline runs the Playwright smoke test on the local stack for PRs touching `ui/**` or `api/**`. Issue #66 gets automatic Playwright runs against TEST.
- Node 22 everywhere: CI, `deploy-swa.yml`, `engines`, docs.
- Hygiene on every PR to `main`: spec §10 rules plus front-matter validation, runnable locally.

## Edge cases (AI-proposed, user-confirmed)
- A backup step fails (dump, expired Google token, upload) → job fails, GitHub failure email; cleanup runs only after a successful upload, so older backups survive.
- The dump goes only to the Drive folder: never a GitHub artifact, never printed in the log.
- Cleanup touches only backup files (name pattern); other files in the Drive folder stay.
- In CI a missing or unreachable Postgres fails the Db tests; locally they still skip as not verified.
- A failed e2e run uploads the Playwright report, traces and screenshots (synthetic data) as an artifact kept 14 days.
- Hygiene accepts umbrella front matter (`kind: umbrella`, `track: n/a`); `parent` is optional.
- Concurrency: a newer push cancels the older e2e run; two backup runs never overlap.

## Improvement assessment
The deploy workflows use outdated action versions (`checkout@v3`, `setup-dotnet@v1`, `azure/login@v1`, `appservice-settings@v1`); they deploy prod and can only be checked after a merge → deferred candidate, not in scope.
