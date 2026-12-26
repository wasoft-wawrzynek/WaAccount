# Local development

There are two ways to run the app on your machine. Both start the Api, the UI and the login emulator on the host; they differ in how they start and what the app talks to. They never share a settings file, so you can switch between them without editing anything.

| | Option A: Local stack (`dev-up`, Docker) | Option B: Regular IDE run |
|---|---|---|
| Start | `app/local-stack/dev-up.ps1` | Visual Studio / Rider (Api), VS Code or a terminal (UI) |
| Settings | fixed in `dev-up.ps1`, the same for everyone; no file or environment variable changes them | your `local.settings.json` |
| Database | Docker Postgres on `localhost:5433`, synthetic seed | a real Postgres from your connection strings (e.g. the Supabase test project) |
| Google, email, NBP | always fakes writing to `.local/` | real, or fake per service (`ExternalServices__*__UseFake`) |
| Secrets needed | none | DB connection strings, Google OAuth, Resend key |
| Who uses it | you and agents | **you only**: agents never connect to real data |

## Processes on the host (both options)
| Part | Runs in | Port | Notes |
|---|---|---|---|
| `WaAccount.Api` | Azure Functions Core Tools (IDE or `func start`) | 5000 | |
| Vite dev server | Node | 5173 | hot reload of `app/ui/` |
| SWA CLI emulator | Node | **4280** | **open this in the browser**: serves the UI, proxies `/api` to 5000 and emulates login |

Prerequisites for both: .NET 9 SDK, Node 22.12+, Azure Functions Core Tools v4 (`func`).

**Claude Code, once per clone:** add these `ask` rules to the git-ignored `.claude/settings.local.json` (create it if missing), so agents ask before `git commit`, `git push` and `git switch` on your machine. They are not in the shared `.claude/settings.json` because cloud sessions commit and push on their own ([git.md](../.agents/rules/git.md#cloud-sessions-claude_code_remotetrue)).
```json
{ "permissions": { "ask": [
  "Bash(git commit *)", "PowerShell(git commit *)",
  "Bash(git push *)", "PowerShell(git push *)",
  "Bash(git switch *)", "PowerShell(git switch *)"
] } }
```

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

### A.2 Start and stop
```powershell
./app/local-stack/dev-up.ps1                    # Postgres, Api (5000), Vite (5173), emulator (4280)
./app/local-stack/dev-up.ps1 -Seed default      # same, after dropping and reseeding the module schemas (-Seed empty: schemas only)
./app/local-stack/dev-up.ps1 -WithSchedules     # also Azurite and the Schedules host (7071); checks that every timer function is listed
./app/local-stack/dev-down.ps1                  # stops processes and containers, keeps data and .local/
./app/local-stack/dev-down.ps1 -Reset           # also deletes the database volume and the stack folders in .local/ (keeps .local/snapshots/)
```
Then open http://localhost:4280, log in, and in the emulator form set **User ID** to `test-user-id` (any user name). Module roles come from the API (`/api/auth/roles`); `AdminIds__0` unlocks Invoices and Degiro.

What `dev-up` does:
- **Data:** without `-Seed` it keeps the data and the Api applies pending migrations on start. An empty database gets the `default` scenario:
  - `default`: user `test-user-id` with data in all four modules. The Invoices time log is anchored to today in Europe/Warsaw, whatever the machine's time zone (UTC in cloud sessions and CI would shift the month around midnight): the previous month is complete, the current one is not.
  - `empty`: schemas only, for first-use flows.
- **Settings:** the values are defined in the script: Docker Postgres, all fakes, admin `test-user-id`. Each host is built into `.local/dev/build/<host>/` (not the IDE's `bin/`) and gets a generated `local.settings.json` there. The same values are also passed as environment variables, so your own `local.settings.json` and variables in your shell are ignored. To change the stack, change the script and commit it. The only knob is `WAACCOUNT_DB_PORT` (default 5433). Why: agents run this stack too, and a half-edited settings file or a stray variable must not send it to real services or a remote database. Don't add a committed stack settings file, a personal override, an `-AllowRealServices` switch or launch profiles; all were rejected as too much to remember.
- **Stops early, before starting anything,** when Docker is not running, a port is busy (it names the process) or the stack is already running.
- **Processes** run in the background and log to `.local/dev/logs/`. `-WithSchedules` reuses an Azurite that is already running on 10000–10002.
- **Debugging:** in Visual Studio use *Debug → Attach to Process* and pick the `dotnet` process of `WaAccount.Api`.
- **Shared:** you and agents use the same Docker database, so a `-Seed` resets it for both.

### A.3 Using it for tests
- **Manual QA:** click through the four modules on 4280. Invoice PDFs and emails show up in `.local/outbox/`, not in Drive or the mailbox.
- **Reset between test runs:** `dev-down`, then `dev-up -Seed default`; or run the seeder by hand while the stack runs.
- **Inspect data:** `docker compose -f app/local-stack/docker-compose.yml exec postgres psql -U postgres -d waaccount`, or connect any SQL client to `localhost:5433`.
- **Direct API calls** without the emulator: set `DisableAuthentication=true` (a fixed test user) and call `http://localhost:5000/api/...`. That is its only use: the stack and Playwright sign in through the emulator so roles and several users go through the real `SwaAuthenticationMiddleware`. Make the slow emulator (#71) faster without bypassing that path.
- **DB tests** (`Category=Db`): set `WAACCOUNT_TEST_DB=Host=localhost;Port=5433;Database=postgres;Username=postgres;Password=postgres` and run `dotnet test --filter Category=Db` in `app/api/`. Each test class creates its own `waaccount_test_<random>` database on that server and drops it afterwards, so the seeded `waaccount` database is untouched. Without the variable or the server, these tests are skipped, which means not verified; with `WAACCOUNT_TEST_DB_REQUIRED=true` (set in CI) they fail instead. Only localhost is accepted.
- **UI smoke test** (Playwright): with the stack up on the `default` seed, run `npm run e2e` in `app/ui/` (once per machine: `npx playwright install chromium`). It logs in through the emulator as `test-user-id`, opens all four modules in one page and writes a screenshot of each to `.local/playwright/screenshots/`; the report and failure traces go to `.local/playwright/`. It is not part of `npm test`; `pr-e2e-tests.yml` runs it in CI on the same stack. The emulator serves the Vite dev bundle slowly (~12 s per full page load), so specs should load the app once and navigate inside it.
- **Component tests** (`*.test.tsx` in `app/ui/src`) run in jsdom with React Testing Library as part of `npm test`; plain `*.test.ts` files run in Node.
- **Remote test database** (Supabase test project, operator only): `ops/reset-test-db/README.md`.

---

## Option B: Regular IDE run (real services)
This is the way the app was developed before the local stack: no Docker, real connections, and fakes only where you switch them on. Use it to check behaviour against real integrations or a real database, for example a Google Sheets layout change or a migration on a copy of real data. `dev-up` never reads or changes these settings.

### B.1 Settings
`app/api/WaAccount.Api/local.settings.json` (template: `local.settings.example.json`; the Schedules host has its own pair) with real values:
- `Degiro__`, `Investments__`, `Mortgage__ConnectionString`: your Postgres. Prefer the Supabase test project (synthetic data) to production.
- `GoogleApi__*`: OAuth client and refresh token (`ops/google-oauth`). `Invoices__Resend__*`: Resend key and template ids.
- `Invoices__{Seller,Buyer}__*`, `Invoices__ContractDate`: the details printed on the invoice; the signatory is `Invoices__Resend__FromName`. They live in settings, never in the template, so the repo holds no private data; a missing one stops the invoice before upload and email.
- `ExternalServices__{Google,Email,Nbp}__UseFake`: `false` or missing means the real service; `true` means the fake writing to `.local/outbox/`. Mix as needed, e.g. a real DB with `ExternalServices__Email__UseFake=true` so no email leaves the machine. A missing value means real so production needs no setting; there is deliberately no global switch.
- `RunMigrations=true` only if the Api should migrate that database on start; production is migrated by `deploy-swa.yml`.
- `AdminIds__0`: your real user id, to see Invoices and Degiro.

### B.2 Start
1. Api: run the `WaAccount.Api` launch profile from Visual Studio or Rider (it already passes `--port 5000`), or `func start --port 5000` in `app/api/WaAccount.Api` from VS Code or a terminal. Breakpoints work as usual.
2. UI: `npm run swa:dev` in `app/ui`, then open http://localhost:4280 and log in through the emulator with your user id.

### B.3 Side effects
Side effects are real: invoice runs upload to Drive and send emails, and imports and edits change that database. Switch to Option A for anything you would not do in production.
