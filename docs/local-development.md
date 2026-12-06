# Local development

There are two ways to run the app on your machine. Both start the Api, the UI and the login emulator on the host (from the IDE or a terminal); they differ only in what the app talks to.

| | Option A: Local stack (Docker) | Option B: Regular IDE run (real services) |
|---|---|---|
| Database | Docker Postgres on `localhost:5433`, synthetic seed | a real Postgres from your connection strings (e.g. the Supabase test project) |
| Google, email, NBP | fakes writing to `.local/` | real Google Drive/Sheets, Resend, NBP |
| Secrets needed | none | DB connection strings, Google OAuth, Resend key |
| Who uses it | you and agents | **you only**: agents never connect to real data |

## Processes on the host (both options)
| Part | Runs in | Port | Notes |
|---|---|---|---|
| `WaAccount.Api` | Azure Functions Core Tools (IDE or `func start`) | 5000 | |
| Vite dev server | Node | 5173 | hot reload of `ui/` |
| SWA CLI emulator | Node | **4280** | **open this in the browser**: serves the UI, proxies `/api` to 5000 and emulates login |

Prerequisites for both: .NET 9 SDK, Node 20+, Azure Functions Core Tools v4 (`func`).

---

## Option A: Local stack (Docker, synthetic data)
Everything runs against synthetic data and fake external services. No step needs a production secret or the production database.

### A.1 What runs in Docker
| Part | Port | Notes |
|---|---|---|
| Postgres 16 | 5433 (`WAACCOUNT_DB_PORT`) | DB `waaccount`, user/password `postgres`; one schema per module; data kept in the `postgres-data` volume |
| Azurite (Storage emulator), profile `schedules` | 10000–10002 | only needed by `WaAccount.Schedules` (timer triggers) |

Fakes (switches `ExternalServices__{Google,Email,Nbp}__UseFake`) write to the git-ignored `.local/` folder: `outbox/drive/` (invoice PDFs, exports), `outbox/sheets/`, `outbox/mail/` (emails as JSON + PDF); the Invoices time log is read from `fixtures/sheets/<spreadsheetId>.json`.

Extra prerequisites: Docker Desktop, PowerShell 7.

### A.2 Start
1. Database: `docker compose up -d` (add `--profile schedules` for Azurite).
2. Data: `dotnet run --project api/WaAccount.LocalSeed -- --scenario default`.
   It drops and recreates the three module schemas, so run it again whenever you want a clean state. It only works against `localhost`.
   - `default`: user `test-user-id` with data in all four modules. The Invoices time log is anchored to today: the previous month is complete, the current one is not.
   - `empty`: schemas only, for first-use flows.
3. API settings: `api/WaAccount.Api/local.settings.json` (copy of `local.settings.example.json`) with at least these `Values`. Never use production connection strings here.
   ```
   "Degiro__ConnectionString":      "Host=localhost;Port=5433;Database=waaccount;Username=postgres;Password=postgres",
   "Investments__ConnectionString": "<same>",
   "Mortgage__ConnectionString":    "<same>",
   "ExternalServices__Google__UseFake": "true",
   "ExternalServices__Email__UseFake":  "true",
   "ExternalServices__Nbp__UseFake":    "true",
   "Invoices__SpreadsheetId": "local-time-log",
   "AdminIds__0": "test-user-id",
   "DisableAuthentication": "false",
   "RunMigrations": "false"
   ```
4. API: `cd api/WaAccount.Api` then `func start --port 5000` (or the IDE launch profile).
5. UI and login emulator: `cd ui` then `npm run swa:dev`.
6. Browser: open http://localhost:4280, log in, and in the emulator form set **User ID** to `test-user-id` (any user name). Module roles come from the API (`/api/auth/roles`); `AdminIds__0` unlocks Invoices and Degiro.

### A.3 Using it for tests
- **Manual QA:** click through the four modules on 4280. Invoice PDFs and emails show up in `.local/outbox/`, not in Drive or the mailbox.
- **Reset between test runs:** rerun the seeder (A.2 step 2).
- **Inspect data:** `docker compose exec postgres psql -U postgres -d waaccount`, or connect any SQL client to `localhost:5433`.
- **Direct API calls** without the emulator: set `DisableAuthentication=true` (a fixed test user) and call `http://localhost:5000/api/...`.
- **DB tests** (`Category=Db`): set `WAACCOUNT_TEST_DB=Host=localhost;Port=5433;Database=postgres;Username=postgres;Password=postgres` and run `dotnet test --filter Category=Db` in `api/`. Each test class creates its own `waaccount_test_<random>` database on that server and drops it afterwards, so the seeded `waaccount` database is untouched. Without the variable or the server, these tests are skipped, which means not verified. Only localhost is accepted.

### A.4 Stop
- `docker compose down` stops the containers and keeps the data.
- `docker compose down -v` also deletes the database volume.
- Delete `.local/outbox/` to clear the fake output.

> Status (Phase 2, T4): Docker and the seeder are verified. Steps A.2 3–6 have not been run end to end yet. `scripts/dev-up.ps1` / `dev-down.ps1` (T6) will automate them and update this section.

---

## Option B: Regular IDE run (real services)
This is the way the app was developed before the local stack: no Docker, no fakes, real connections. Use it to check behaviour against real integrations or a real database, for example a Google Sheets layout change or a migration on a copy of real data.

### B.1 Settings
`api/WaAccount.Api/local.settings.json` (from `local.settings.example.json`) with real values:
- `Degiro__`, `Investments__`, `Mortgage__ConnectionString`: your Postgres. Prefer the Supabase test project (synthetic data) to production.
- `GoogleApi__*`: OAuth client and refresh token (`ops/google-oauth`). `Invoices__Resend__*`: Resend key and template ids.
- **No `ExternalServices__*__UseFake` switches**: a missing switch means the real service. You can also mix, e.g. real DB with `ExternalServices__Email__UseFake=true` so no email leaves the machine.
- `RunMigrations=true` only if the Api should migrate that database on start; production is migrated by `deploy-swa.yml`.
- `AdminIds__0`: your real user id, to see Invoices and Degiro.

### B.2 Start
1. Api: run the `WaAccount.Api` launch profile from Visual Studio or Rider (it already passes `--port 5000`), or `func start --port 5000` in `api/WaAccount.Api` from VS Code or a terminal. Breakpoints work as usual.
2. UI: `npm run swa:dev` in `ui`, then open http://localhost:4280 and log in through the emulator with your user id.

### B.3 Side effects
Side effects are real: invoice runs upload to Drive and send emails, and imports and edits change that database. Switch to Option A for anything you would not do in production.
