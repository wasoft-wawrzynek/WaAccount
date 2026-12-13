# Plan: Agent tools (Phase 4)

Brief: `01-brief.md`. UX: skipped (no user interface).

## Decisions
- Existing CLI before own code: `gh`, `az`, Graph PowerShell and `psql` are maintained, documented and known to agents; code only for Google Sheets, where nothing fits and the app's OAuth token is far too broad.
- Every tool keeps its config in its own git-ignored `.env` with tool-prefixed variables (D16); `.env.example` is committed. Credential files (Google key JSON) live outside the repo; `.env` holds the path.
- The two Azure tools never share a login: each login script sets its own `AZURE_CONFIG_DIR` under `.local/` (`az-app`, `az-tenant`), so a delegated owner login can't leak into `azure-app` recipes.
- `azure-app` uses a service principal (Reader on `rg-waaccount` + Log Analytics Reader), so it can't change anything; app settings are out because listing them needs a write-level action.
- `azure-tenant` is delegated with read-only scopes (`User.Read.All`, `Directory.Read.All`, `Policy.Read.All`, `RoleManagement.Read.Directory`, `UserAuthenticationMethod.Read.All`, `AuditLog.Read.All`); `.claude/settings.json` gets `ask` rules for mutating `az` verbs and Graph writes (`New-Mg*`, `Update-Mg*`, `Remove-Mg*`, non-GET `Invoke-MgGraphRequest`).
- `supabase` converts the Npgsql connection string (same format as `WAACCOUNT_TEST_DB_CONNECTION`) to `PG*` variables for `psql` in `postgres:17-alpine` (image already used by `ops/db-backup`); default `PGOPTIONS=-c default_transaction_read_only=on`.
- `google-sheets`: TypeScript run with `tsx`, `google-auth-library` + Sheets/Drive REST through `fetch`; commands `list`, `tabs <id>`, `read <id> <range> [--formulas] [--max-rows N]`; output TSV.
- No ADR: tools, not the app. The "why" of each choice goes into `.agents/tools/README.md`.

## Contracts
- none for the app. Process: hard rule 4 in `AGENTS.md` gains the Google Sheets exception; `docs/sdlc.md` line "Agents never … touch production data" follows.

## Tasks
### T1 Registry, gh and rule changes
- **Goal:** one place lists every tool; `gh` recipes for runs, failed and full job logs (90-day retention), issues and labels; rule 4 exception written.
- **Files:** add `.agents/tools/README.md`; change `AGENTS.md` (repo map, hard rule 4), `docs/sdlc.md`.
- **Test scope:** docs only; run each `gh` recipe from the README live on this repo; `.agents/scripts/check-work.ps1`.

### T2 supabase
- **Goal:** `query.ps1 -Sql|-File [-Write] [-MaxRows 500]` against the test project, guarded as in the brief.
- **Files:** add `.agents/tools/supabase/{README.md,.env.example,query.ps1}`.
- **Test scope:** scripted runs against the local stack Postgres as stand-in: unconfigured exit, target printed with masked password, `INSERT` refused without `-Write`, allowed with it, truncation notice; live run on the test project by the user (manual).

### T3 azure-app
- **Goal:** SP setup steps for the user, `connect.ps1`, recipes: SWA and Function App status, App Insights exceptions, failed requests and traces (24 h, top 100).
- **Files:** add `.agents/tools/azure-app/{README.md,.env.example,connect.ps1}`.
- **Test scope:** after the user creates the SP: login, each recipe live, a write attempt fails with `AuthorizationFailed`; whether both apps really send to App Insights is checked and reported (missing → Fix thread candidate).

### T4 azure-tenant
- **Goal:** `connect.ps1` (device code, read scopes), recipes for users and guests, RBAC on `rg-waaccount` and the subscription, directory roles, CA policies or security defaults, admin auth methods, lockout check, SWA role invitations.
- **Files:** add `.agents/tools/azure-tenant/{README.md,.env.example,connect.ps1}`; change `.claude/settings.json` (`ask` rules).
- **Test scope:** user signs in by device code; each recipe live; P1-only data reported as unavailable; an `ask` prompt appears for `az role assignment create`.

### T5 google-sheets
- **Goal:** the TypeScript CLI in the brief, with the guards for unconfigured, not shared and truncation.
- **Files:** add `.agents/tools/google-sheets/{README.md,.env.example,package.json,package-lock.json,tsconfig.json,src/*.ts,src/*.test.ts}`.
- **Test scope:** TDD with `node --test` (through `tsx`): config errors, 403 → share hint naming the SA email, row cap and truncation notice, formulas flag, all against a fake `fetch`; then `list`, `tabs`, `read` live on one sheet the user shares.

## Tidy-first
- none.

## Module health / improvements
- No app module touched. Deferred candidate: update the outdated actions in `deploy-swa.yml` and `deploy-schedules.yml` (`actions/checkout@v3`, `azure/login@v1`, Node 20 deprecation warnings).
- Manual (user): install `az` (winget) for T3/T4; create the SP (T3); create the GCP project, service account and key, enable the Sheets and Drive APIs, share the sheets (T5); fill each tool's `.env`.
