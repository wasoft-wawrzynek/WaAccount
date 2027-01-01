# Architecture

WaAccount is a personal finance app: each module solves one money task for its owner and the people the owner invites. Target: every module is available to invited users. Today Invoices and Degiro are owner-only (`AdminIds` config), while Investments and Mortgage give their role to every signed-in user. Why the app is built this way: [architecture decision records](adr/README.md).

## Modules
Each module is a separate logical component: it owns its HTTP functions, logic and database schema, and it references only `WaAccount.Common` and its own `.Database`. `WaAccount.Api` and `WaAccount.Schedules` are thin hosts that compose the modules.

- **Invoices**: monthly B2B invoicing with no manual steps.
  - **In:** a time-log Google Sheet with one tab per year (hourly rate, hours, extra services).
  - **Out:** a PDF invoice (QuestPDF from `Resources/Invoice_template.svg`, 23% VAT), uploaded to Google Drive and emailed through Resend. A reminder email goes out instead when the log has unfilled business days.
  - Also shows a *holiday fund* (from July 2026): money to set aside for unpaid time off.
  - **Storage:** no database. A PDF on Drive marks the month as processed.
- **Degiro**: PIT-38 figures and portfolio tracking for a Degiro brokerage account.
  - **In:** a CSV upload, imported as a background job that the UI polls; its status lives in memory.
  - Rows are classified and sales are matched to purchase lots FIFO. Amounts are converted at the NBP rate of the day before each transaction.
  - **Out:** sales, dividend and fee history; PIT year summaries with dividend tax and loss carryforward; exports to a Google Sheet or Excel.
  - **Schema:** `degiro`.
- **Investments**: a net-worth ledger across accounts and currencies.
  - Operations are external flows, income, transfers and valuation adjustments. Balances are valued in PLN at today's NBP rate; views are summary, diversification and external flows.
  - *Self-loans* are money lent to yourself from savings and paid back with interest. Interest accrues every 31 Dec (Warsaw time) at `SelfLoanInterestRate`.
  - **Schema:** `investments`.
- **Mortgage**: planning overpayments.
  - **In:** the real mortgage (disbursements, WIBOR rate changes, overpayments). An event simulation in `Domain/ScheduleGenerator.cs` turns it into the installment schedule.
  - Projections and what-if scenarios are compared on cost and end date.
  - A mortgage is shared through `MortgageUsers`; a `mortgage-admin` role manages users.
  - **Schema:** `mortgage`.

## Shared parts
- **Auth:** Azure Static Web Apps login (GitHub, Google).
  - The API reads the `x-ms-client-principal` header (`SwaAuthenticationMiddleware`).
  - `/auth/roles` upserts the user in the module databases and adds module roles through each module's `IRolesEnricher`.
  - The UI guards each module route by role. `DisableAuthentication=true` swaps in a fixed test user.
- **API pipeline:** auth, then exception handling (`InvalidOperationException` returns 400), then FluentValidation of request bodies (400).
- **Currency:** `NbpExchangeRateClient` returns the NBP table A mid rate for a date. When no rate was published that day it steps back up to 10 days. The caller chooses the date.
- **Data:** a single Supabase Postgres, used as plain Postgres through Npgsql. Each module has its own connection string, schema and `__EFMigrationsHistory`. Isolation is done in the application through `UserId` filters; there is no Postgres row-level security.
- **Schedules** (`WaAccount.Schedules`, timer-only):
  - Invoices: daily on the 23rd–31st at 08:00 UTC. It processes the month on the last business day and on the days 3 and 1 before it.
  - Investments: hourly; it accrues self-loan interest on 31 Dec.
  - Degiro, Mortgage: a nightly keep-alive query.

## Runtime
| Part | Runs on |
|---|---|
| UI + `WaAccount.Api` | Azure Static Web App `waaccount-ui` (API is a linked .NET 10 isolated Functions app) |
| `WaAccount.Schedules` | Function App `waaccount-api` |
| Telemetry | App Insights `waaccount-api`, workspace-based on Log Analytics `log-waaccount` (both in `rg-waaccount`); both apps get `APPLICATIONINSIGHTS_CONNECTION_STRING` from the deploy workflows. Why: a setting made by hand in the portal was lost unnoticed, and the old workspace sat in an auto-created group that was deleted, so ingestion stopped for months |
| Database | Supabase Postgres |
| Google Drive, Sheets | OAuth refresh token (Invoices, Degiro) |
| Email | Resend hosted templates (Invoices); `app/email-templates/` holds their source, with `CONTACT_EMAIL` to replace by the real address when pasting into Resend |

## CI/CD (`.github/workflows/`)
How these checks fit into the development process (branches, gates, test strategy): [sdlc.md](sdlc.md).

- `pr-backend-tests.yml`: PR to `main` touching `app/api/**` or the workflow itself builds and tests the solution, including the `Category=Db` tests against a `postgres:16-alpine` service; `WAACCOUNT_TEST_DB_REQUIRED=true` makes them fail, not skip, when it is unreachable.
- `pr-frontend-tests.yml`: PR to `main` touching `app/ui/**` or the workflow itself runs `npm ci`, lint, `npm test` and `npm run build` in `app/ui/` on Node 22.
- `pr-e2e-tests.yml`: PR to `main` touching `app/ui/**`, `app/api/**`, `app/local-stack/**` or the workflow itself starts the local stack on an Ubuntu runner (`app/local-stack/dev-up.ps1 -Seed default -WithSchedules`, which also checks that the Schedules host lists its timers), runs the Playwright smoke test and stops the stack. On failure it uploads the Playwright report, traces and stack logs (synthetic data) as an artifact kept 14 days. A newer push cancels the older run.
- `pr-no-thread-files.yml`: every PR, into any branch, fails while its head commit still tracks files under `work/`. Cloud sessions commit their thread folder on the thread's branch until the thread closes (`.agents/workflow.md`, Thread folder); the check keeps such a PR from looking ready before that. A notice names a PR whose commits touched `work/` at any point: it must be squash-merged.
<<<<<<< HEAD
- `deploy-swa.yml`: push to `main` touching `app/ui/**` or `app/api/**` applies the EF migrations of the three databases to prod, deploys the Static Web App (its build picks Node from `app/ui/package.json` `engines`, `>=22.12`) and sets its app settings. Both deploys first stop when an invoice setting or the `APPLICATIONINSIGHTS_CONNECTION_STRING` secret is missing in the `PROD` environment.
- `deploy-schedules.yml`: push to `main` touching `app/api/**` builds and deploys `WaAccount.Schedules` and sets its app settings.
=======
- `deploy-swa.yml`: push to `main` touching `app/ui/**` or `app/api/**` applies the EF migrations of the three databases to prod, deploys the Static Web App (its build picks Node from `app/ui/package.json` `engines`, `>=22.12`) and sets its app settings. Both deploys first stop when an invoice setting is missing in the `PROD` environment.
- `deploy-schedules.yml`: push to `main` touching `app/api/**` builds `WaAccount.Schedules`, sets the .NET version of the Function App when it differs and deploys. The Static Web App takes its API version from `apiRuntime` in `app/ui/staticwebapp.config.json`; both must match `TargetFramework`.
>>>>>>> origin/main
- `db-backup.yml`: on the 1st of each month (and on demand) dumps the prod module schemas with `ops/db-backup`, uploads the file to a private Google Drive folder and keeps the newest 12 backups there; PROD environment, runs never overlap.

## Ops tools
- `ops/google-oauth`: a one-off console tool that obtains the Google refresh token.
- `ops/db-backup`: a pwsh script that `pg_dump`s the module schemas (Docker, `postgres:17-alpine`) into one restorable file, and one that uploads it to Drive with 12-file retention; its README has the setup of the monthly workflow and the manual restore steps.
- `ops/reset-test-db`: resets the module schemas of the remote test database to a synthetic seed scenario.
- `ops/cloud-setup`: the setup script pasted into the Claude Code cloud environment (.NET 10, `pwsh`, Postgres login) and the `SessionStart` hook that starts Postgres in a cloud session and fast-forwards a checkout older than GitHub.
