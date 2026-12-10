# Plan: Folder clean-up before Phase 4

Brief: `01-brief.md`. UX: skipped (no user-facing change).

## Decisions
- Folders are moved whole with a file-system move (`Move-Item`), then staged; git records renames and ignored files travel unread – brief edge case 2. VS and running hosts are closed first (locked `.vs/`, `bin/`).
- `.local/` stays at the repo root – `LocalDirectory` (finds `.git`), Playwright, the e2e artifact upload and `dev-common.ps1` all agree on it; only relative paths to it change.
- `dev-common.ps1` `RepoRoot` becomes two levels above `app/local-stack/`; compose keeps `--project-directory $RepoRoot` and `name: waaccount`, so the existing `waaccount_postgres-data` volume keeps its data.
- `-Reset` removes `.local/dev`, `fixtures`, `outbox`, `playwright` by name instead of `.local/` – an allow-list never deletes something new (`snapshots/`, Phase 4 tool files).
- `.gitignore`: drop `snapshots/` (covered by `.local/`); `tools/*/.env` → `.agents/tools/*/.env`.
- Work stays on `feature/agentic-workspace` – the parent thread's branch; no branch change needed.

## Contracts
- none (no API, DTO, DB schema or migration change; SWA `app_location`/`api_location` change only with the repo layout)

## Tasks
### T1 Move folders and repair builds, workflows, scripts
- **Goal:** everything builds, tests, runs locally and would deploy from `app/`, `.agents/scripts/`, `.local/snapshots/`.
- **Files:** move `api/` → `app/api/`, `ui/` → `app/ui/`, `templates/` → `app/email-templates/`, `docker-compose.yml` + `scripts/dev-*.ps1` → `app/local-stack/`, `scripts/check-work.ps1` → `.agents/scripts/`; delete empty `scripts/`, `snapshots/`. Change: `dev-common.ps1` (`RepoRoot`, compose `-f`), `dev-up.ps1` (`app/api/…`, `app/ui`), `dev-down.ps1` (`-Reset`), `check-work.ps1` (`WorkDir`), compose header comment, `app/ui/playwright.config.ts` (`../../.local`), all 7 `.github/workflows/*.yml` (path filters, commands, `cache-dependency-path`, SWA locations, Schedules output), `ops/db-backup/backup-db.ps1` (default `.local/snapshots`), `ops/reset-test-db/reset-test-db.ps1` (`app/api/WaAccount.LocalSeed`), `.gitignore`.
- **Test scope:** `dotnet test app/api/WaAccount.Api.sln` (Release, Db tests against Docker Postgres; skipped = not verified); in `app/ui`: `npm test`, `npm run lint`, `npm run build`; `app/local-stack/dev-up.ps1 -Seed default -WithSchedules` + Playwright smoke + `dev-down.ps1`; `dev-down.ps1 -Reset` with a dummy file in `.local/snapshots/` → file survives, stack folders gone; `.agents/scripts/check-work.ps1` passes; deploy replay: Schedules `dotnet build --output app/api/output`, the three `dotnet ef migrations script` commands, SWA `app_location` folder holds `package.json` and `api_location` holds the Api project; `git status` shows renames, no stray `api/`, `ui/` left.

### T2 Update docs and references
- **Goal:** every doc, deferred item, decision record and agent file points at the new paths.
- **Files:** `AGENTS.md` (repo map, verify commands), `docs/architecture.md`, `docs/local-development.md`, `docs/sdlc.md`, `docs/deferred/*.md` (+ index if it names paths), `docs/decisions/*.md`, `.agents/orchestrator.md` (check-work path), `ops/*/README.md`, `ops/db-backup/upload-backup.ps1` example, `.github/copilot-instructions.md` if it names paths, comments in `app/api/WaAccount.LocalSeed/SeedConfiguration.cs`.
- **Test scope:** `git grep -n -E "(^|[^a-zA-Z_./-])(api|ui|templates|scripts|snapshots)/|docker-compose\.yml" -- ':!work'` reviewed hit by hit: every hit is a new path, a URL route (`/api/*`) or `.agents/templates/`; `.agents/scripts/check-work.ps1` passes. No code change → no test run needed beyond T1.

## Tidy-first
- none

## Module health / improvements
Path handling is centralised (`RepoRoot` in `dev-common.ps1`, `LocalDirectory`), so the move touches few lines. `-Reset` scope fixed in T1. Deferred items `local-stack-isolation` and `full-docker-profile` stay open; only their paths change. `docs/decisions/` candidate for Close: the repo layout (`app/`, `.agents/`, root shared folders).
