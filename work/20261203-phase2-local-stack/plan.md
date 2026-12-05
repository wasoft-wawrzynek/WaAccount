# Plan: Phase 2 – Local stack

Brief: `brief.md`. UX: skipped (no UI flow change).

## Decisions
- Common gets `Google/` (options, credential + service factory, `IGoogleDriveService`, `IGoogleSheetService`) and the Google packages at one version (1.70) – C3 as refined; Invoices/Degiro drop their own Google packages and `GoogleApiOptions` copies.
- Fakes for Common seams live in Common (`Fakes/`), the email fake in Invoices – each fake sits next to its seam.
- Mode switch read once per module in `Add<Module>`, helper `ExternalServicesOptions.IsFake(service)` in Common – no new DI framework; missing = `Real` keeps prod untouched.
- Outbox and fixture root: `WAACCOUNT_LOCAL_DIR` (default `<repo>/.local`); Sheets fake reads `.local/fixtures/sheets/<spreadsheetId>.json`, written by the seeder – the time log anchored to today stays in one generator.
- NBP fake: base rate per currency + 0.01 × (day-of-year mod 10), date as requested by the caller – deterministic, "day before" stays visible (domain rule: rate date unchanged).
- `WaAccount.LocalSeed` is a host (references the three `.Database` projects and `WaAccount.Degiro` for the CSV import via MediatR) – same rule as Api/Schedules; localhost guard unless run by `reset-test-db.ps1` with `--allow-remote` after its own confirmation.
- DB fixture in new `api/WaAccount.TestSupport` with `Xunit.SkippableFact` (xUnit 2.9 has no dynamic skip); env `WAACCOUNT_TEST_DB` – skipped tests show as skipped, reported as not verified.
- Schedules host-start check: poll `GET /admin/functions` on the Schedules port until 4 timer functions are listed or 60 s → fail.

## Contracts
- API/DTO/DB schema: none. Config: new optional `ExternalServices__{Google,Email,Nbp}__UseFake` (bool, default false = real); no prod app-setting change.
- Internal: Invoices/Degiro Google interfaces replaced by Common ones + module services (`IInvoiceStorage`, `IYearSummaryWriter`).

## Tasks
### T1 Tidy-first: Google seam in Common + Invoices on top
- **Goal:** Common owns module-agnostic Drive/Sheets services; Invoices uses them through `IInvoiceStorage` and `LogSheetReader`, behaviour unchanged.
- **Files:** add `Common/Google/**`; change `Common.csproj`, `Invoices/Extensions/ServiceCollectionExtensions.cs`, `Invoices/Services/**` (storage, `LogSheetReader`, delivery), `Invoices/Commands/*`, `Invoices/Queries/GetInvoiceStatusQuery.cs`; delete `Invoices/Services/Google/**`, `Invoices/Configuration/GoogleApiOptions.cs`; tests: mock setup only.
- **Test scope:** `WaAccount.Invoices.Tests` all green, assertions untouched; new unit tests for `InvoiceStorage` (year/month folder path, URL lookup) against a mocked Drive service.

### T2 Tidy-first: Degiro year summary writer
- **Goal:** `ExportYearSummaryCommand` only orchestrates; Drive path + Sheets formatting live in `YearSummaryWriter` on the Common seams.
- **Files:** add `Degiro/Services/Export/{IYearSummaryWriter,YearSummaryWriter}.cs`; change the command, `Degiro/Extensions/ServiceCollectionExtensions.cs`, `Degiro.csproj`; delete `Degiro/Configuration/GoogleApiOptions.cs`.
- **Test scope:** `WaAccount.Degiro.Tests`; new tests: command passes year data to the writer; path-format resolution (`{year}`, unknown macro → error) via mocked Drive.

### T3 Fakes and per-service switches
- **Goal:** with all three switches `Fake`, Api and Schedules build without Google/Resend secrets and write to `.local/outbox/`.
- **Files:** add `Common/ExternalServices/**`, `Common/Fakes/{FakeGoogleDriveService,FakeGoogleSheetService,FakeNbpExchangeRateClient}.cs`, `Invoices/Services/Email/FakeEmailService.cs`; change module `Extensions/ServiceCollectionExtensions.cs` (Invoices, Degiro, Investments, Common currency).
- **Test scope:** Common has no test project → fakes tested in `Invoices.Tests` (Drive/Sheets/email) and `Degiro.Tests` (NBP determinism, Sheets JSON); DI test per module: Fake mode, no secrets → provider resolves handlers; missing switch → Real.

### T4 Docker Postgres + LocalSeed
- **Goal:** `docker compose up` + `dotnet run --project api/WaAccount.LocalSeed -- --scenario default` gives a migrated DB with synthetic data and the Sheets fixture.
- **Files:** add `docker-compose.yml` (Postgres 16 on 5433, Azurite profile `schedules`), `api/WaAccount.LocalSeed/**` (scenarios, CSV resource, localhost guard, schema reset), sln entry.
- **Test scope:** build; manual run of both scenarios against Docker (output in `tasks/04.md`); DB proof tests come in T5.

### T5 DB test fixture + proof tests
- **Goal:** `dotnet test --filter Category=Db` runs real-Postgres tests, skipped (not verified) when no DB.
- **Files:** add `api/WaAccount.TestSupport/**`; add one `Db` test each in Degiro/Investments/Mortgage `.Tests` (migrate empty DB + load `default` seed); sln + csproj refs.
- **Test scope:** the three DB test projects with and without `WAACCOUNT_TEST_DB`; all existing suites green.

### T6 Dev scripts, settings, reset tool
- **Goal:** `scripts/dev-up.ps1 [-Seed] [-WithSchedules]` / `dev-down.ps1 [-Reset]` implement all brief edge cases; `ops/reset-test-db.ps1` ready for the user.
- **Files:** add `scripts/dev-up.ps1`, `scripts/dev-down.ps1`, `ops/reset-test-db.ps1` (+ README section in `ops/`); change both `local.settings.example.json` (Fake switches, localhost strings, fixes #61); `docs/architecture.md` (short "Local development" section).
- **Test scope:** manual run matrix in `tasks/06.md`: cold start, rerun with/without `-Seed`, Docker off, busy port, remote connection string refused, `-WithSchedules` lists 4 timers, `-WhatIf` of the reset tool.

### T7 FE test setup + Playwright smoke
- **Goal:** component tests can render React; Playwright logs in through the emulator and screenshots the four modules.
- **Files:** change `ui/package.json`, `ui/vite.config.ts` (Vitest jsdom for `*.test.tsx`); add `ui/playwright.config.ts`, `ui/e2e/{auth.ts,smoke.spec.ts}`, one `*.test.tsx`; `.gitignore` if needed.
- **Test scope:** `npm test`, `npm run lint`, `npm run build`; `npx playwright test` against `dev-up` (screenshots in `.local/`).

## Tidy-first
- T1, T2 (spec §11, C3).

## Module health / improvements
- Google SDK version drift fixed in T1/T2. `ExportYearSummaryCommand` split in T2. #61 fixed in T6 (`Closes #61`).
- Deferred candidates: `AddQuestPdf` logs via `Console.WriteLine`, not `ILogger`; Phase 3 could run the Schedules host-start check in CI.
- `docs/decisions/` candidates at Close: per-service fake switches; local auth via SWA emulator; Google adapter in Common.
