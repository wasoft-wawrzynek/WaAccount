# Plan: Phase 3 – CI

Brief: `brief.md`. UX: skipped (no UI).

## Decisions
- Db tests fail in CI through a new `WAACCOUNT_TEST_DB_REQUIRED=true`: the fixture throws instead of setting `SkipReason`. Local runs are unchanged – explicit flag, not the implicit `CI` variable.
- CI Postgres is a `postgres:16-alpine` service on localhost, the same image as `docker-compose.yml`, so `ConnectionGuard.IsLocal` accepts it.
- `pg_dump` runs in a `postgres:17-alpine` container both locally and in CI. No client install is needed, and v17 can dump any older Supabase server. No encryption (user decision): the Drive folder is private, and its access control is the protection.
- The Drive upload and cleanup are pwsh with `Invoke-RestMethod`: refresh token → access token, multipart upload, list `waaccount-backup-*.dump` in the folder, move all but the newest 12 to the trash. Trash rather than delete, so a mistake can be recovered for 30 days. The workflow reuses the `GOOGLE_OAUTH_*` secrets from the PROD environment (full `drive` scope).
- Backup names: `waaccount-backup-<yyyy-MM-ddTHHmmZ>.dump`. The schedule is the 1st of the month at 02:00 UTC, plus `workflow_dispatch`. The concurrency group has `cancel-in-progress: false`.
- `weekly-db-backup.yml` (spec) becomes `db-backup.yml`, so the name doesn't depend on the schedule. Spec D23 changes: monthly, Drive, 12 kept (`docs/decisions/` candidate at Close).
- E2E reuses `scripts/dev-up.ps1 -Seed default -WithSchedules`, which also covers "the Schedules host lists its timers". Then `npm run e2e`, then `dev-down.ps1`.
- Hygiene is `scripts/check-work.ps1`. It fails on: `status: closed`, a missing `state.md`, a missing field (`thread`, `track`, `stage`, `status`, `updated`), an unknown status or a bad date. It warns (`::warning::`) when `updated` is more than 30 days old. With Pester at 3.4, there are no Pester tests; the checks run against temporary `work/` folders.

## Contracts
- Config: new env var `WAACCOUNT_TEST_DB_REQUIRED` (test fixture only). The owner adds a GitHub secret `DB_BACKUP_CONNECTION_STRING` and a variable `DB_BACKUP_FOLDER_ID` (PROD environment). `ui/package.json` `engines` changes to `>=22.12`. No API, DTO or DB change.

## Tasks
### T1 Work hygiene
- **Goal:** every PR to `main` fails on a broken or closed thread and warns on a stale one.
- **Files:** add `scripts/check-work.ps1` and `.github/workflows/work-hygiene.yml`; change `docs/architecture.md` (CI/CD) and `.agents/orchestrator.md` (the Close step can run the script).
- **Test scope:** run the script on the current `work/` (passes) and on temporary copies with a closed thread, a missing field, a missing `state.md` and an old date (fail/warn as specified).

### T2 Backend Db tests in CI
- **Goal:** `pr-backend-tests.yml` runs the `Category=Db` tests against a Postgres service and fails when it is unreachable.
- **Files:** change `api/WaAccount.TestSupport/PostgresDatabaseFixture.cs`, `.github/workflows/pr-backend-tests.yml`, `docs/local-development.md` and `docs/architecture.md`.
- **Test scope:** a red→green test for the required flag (the flag/variable read moved behind a seam, no process-wide env mutation) in one module test project. Then `dotnet test` for the solution with `WAACCOUNT_TEST_DB` on Docker (Db tests pass, none skipped) and with the flag set but no server (Db tests fail).

### T3 Frontend CI and Node 22
- **Goal:** PRs touching `ui/**` run lint, test and build on Node 22, and the repo states Node 22 everywhere.
- **Files:** add `.github/workflows/pr-frontend-tests.yml`; change `ui/package.json` (`engines`), `ui/package-lock.json` (if the root `engines` entry changes), `.github/workflows/deploy-swa.yml` (Node 22), `docs/local-development.md`, `docs/architecture.md`, and the parent thread's `spec.md` §9.
- **Test scope:** `npm ci`, `npm run lint`, `npm test`, `npm run build` in `ui/` on Node 22. The workflow is proven by its first PR run (not verified locally; no `actionlint`).

### T4 E2E pipeline
- **Goal:** PRs touching `ui/**` or `api/**` run the Playwright smoke test against the dev-up stack on an Ubuntu runner.
- **Files:** add `.github/workflows/pr-e2e-tests.yml`; change `scripts/dev-*.ps1` only where Linux CI needs it; change `docs/architecture.md` and `docs/local-development.md`. Update GitHub issue #66 (automatic Playwright against TEST).
- **Test scope:** `dev-up.ps1 -Seed default -WithSchedules` + `npm run e2e` locally (green), `dev-down.ps1`. The Linux run is proven by the first PR run.

### T5 Backup script and restore steps
- **Goal:** a pwsh script writes a restorable dump of the three module schemas, and the README explains backup and restore.
- **Files:** add `ops/db-backup/backup-db.ps1`; delete `backup-db.js`, `package.json`, `package-lock.json` and `.env.example` in `ops/db-backup/`; rewrite `ops/db-backup/README.md`; change `docs/architecture.md` (Ops tools).
- **Test scope:** only against the Docker Postgres with the `default` seed, never prod. Dump, `pg_restore` into a new database, and compare row counts per table.

### T6 Monthly backup workflow to Drive
- **Goal:** `db-backup.yml` dumps prod monthly, uploads to Drive and keeps the newest 12.
- **Files:** add `.github/workflows/db-backup.yml` and `ops/db-backup/upload-backup.ps1`; change `ops/db-backup/README.md` and `docs/architecture.md`.
- **Test scope:** the retention selection (which files go to the trash) is a pure function, run on sample lists (more than 12 / exactly 12 / fewer, plus foreign file names). Upload and cleanup against real Drive: **not verified** by the agent; the owner checks them with a `workflow_dispatch` run.
- **Manual (owner):** add `DB_BACKUP_CONNECTION_STRING` and `DB_BACKUP_FOLDER_ID` to the PROD environment.

### T7 SDLC overview
- **Goal:** reviewers, auditors and new joiners get the development process on one screen, without reading `.agents/`. It's a list of key elements, each with one line and a link to the workflow or file that holds the details.
- **Files:** add `docs/sdlc.md`; link it from `AGENTS.md` (Repo map) and `docs/architecture.md`.
- **Content:** work items (threads, tracks, stages, the go gate), records (`work/`, `docs/decisions/`, `docs/deferred/`, issues), branches and PRs (no direct push to `main`), the PR checks (backend, Db, frontend, E2E, work hygiene), the test strategy (TDD, test per module, real Postgres only where needed), deploys, data policy (synthetic data only, no prod reads), backup and restore, secrets (GitHub environments), and the role of AI agents with the human gates.
- **Limit:** about 1 screen (~40 lines). No duplication of `.agents/` or the workflow files: one line per element plus a link.
- **Test scope:** none (docs only). Every link resolves, and every named workflow and script exists after T1–T6. The root `README.md` from #65 links to it later.

### T8 PR path filters and sdlc wording (review findings 2–3)
- **Goal:** a PR that changes only a PR workflow, or the stack the e2e check starts, runs that check; `docs/sdlc.md` says a stale thread warns, not fails.
- **Files:** change `.github/workflows/pr-{backend,frontend,e2e}-tests.yml` (`paths`), `docs/sdlc.md` and `docs/architecture.md` (CI/CD).
- **Test scope:** none (config and docs). The workflows parse as YAML, `scripts/check-work.ps1` passes; the triggers are proven by the first PR run.

## Tidy-first
- none

## Module health / improvements
- Deploy workflows use outdated actions → deferred candidate (see brief).
- `TestSupport` has no test project of its own; the T2 test lives in a module test project, and the existing deferred item `common-tests-project.md` covers the wider gap.
- Domain checklist: user isolation, money and dates are untouched. Idempotency: a second backup in a month adds a file and pushes the oldest one out of the 12, which is acceptable.
