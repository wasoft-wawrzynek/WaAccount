# Postgres tests for the Mortgage projection transaction and admin filters

- **Why:** `MortgageProjectionService.PersistAsync` skips its transaction when the EF provider is InMemory. That puts a test-only branch in production code, and its rollback is never tested. The seed (`Db/DefaultSeedDbTests.cs`) runs the commit path but ends with `CreateScenarioCommand`, so the recalculation of alternative scenarios and the Postgres cascade of the `ScenarioOverpayments` join rows never run. The admin user and mortgage filters lowercase in SQL (`ToLower().Contains`); Postgres's `lower()` depends on the database locale, while InMemory uses .NET.
- **Cases** (`Category=Db`, in `WaAccount.Mortgage.Tests/Db/`):
  1. A failure after the mortgage's first `SaveChanges` in `PersistAsync` (e.g. a `SaveChangesInterceptor` that fails the schedule save) leaves the mortgage and its main schedule unchanged.
  2. `DeleteOverpaymentCommand` on an overpayment an alternative scenario includes: the overpayment and its join row are gone, and the scenario's installments are recalculated.
  3. The admin user and mortgage filters match regardless of case, a Polish letter included (filter `łukasz` finds `Łukasz`).
- **Also:** remove the provider-name check from `PersistAsync`. `TestContextFactory` then ignores `InMemoryEventId.TransactionIgnoredWarning`, because InMemory throws on `BeginTransactionAsync` by default.
- **Findings:** case 1 needs an interceptor on the context, which `PostgresDatabaseFixture` does not offer yet: build a context from its connection or add a hook there.
- **Already proven:** the commit path and 300 installments per scenario (`Db/DefaultSeedDbTests.cs`).
- **Where:** `app/api/WaAccount.Mortgage/Services/MortgageProjectionService.cs`, `app/api/WaAccount.Mortgage.Database/Repositories/{MortgageRepository,UserRepository}.cs`, `app/api/WaAccount.Mortgage.Tests/Integration/TestInfrastructure/TestContextFactory.cs`, `app/api/WaAccount.Mortgage.Tests/Db/`
- **Size:** M · **Track:** Lite
- **Source:** 20261225-phase6-test-migration
