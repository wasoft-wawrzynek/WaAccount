# Postgres tests for Investments flow paging and operation writes

- **Why:** `OperationRepository.GetExternalFlowOperationsPageAsync` filters, counts and pages in SQL: `Any` over entries and their accounts, OR'd per kind by captured flags. Its doc comment says it must agree with the query's in-memory classification, but `GetExternalFlowOperationsQueryTests` proves that only on InMemory, which runs the predicate as LINQ to objects. On the write side InMemory enforces no foreign key and no cascade, so `OperationRepositoryTests` simulates the save failure with an interceptor, saving an entry for an account that does not exist. A delete plus a valuation rebalance in one `SaveChanges` is never run against real cascades either.
- **Cases** (`Category=Db`, in `WaAccount.Investments.Tests/Db/`):
  1. Port `Handle_DatabaseKindFilterAgreesWithClassification_AndPagesExcludePlainTransfers` from `GetExternalFlowOperationsQueryTests`: for each kind the page matches the classification, total count and `Skip`/`Take` pages hold, the year filter applies.
  2. `OperationRepository.AddAsync` with an entry for an account that does not exist fails on the foreign key (`DbUpdateException`), and the next `AddAsync` on the same context saves: the detach works on a real failure.
  3. `DeleteOperationCommand` on an earlier deposit with a later market valuation: the operation and its entries are gone and the valuation's delta is rewritten in the same save (as `MarketValuationRebalanceCommandTests.DeletingEarlierDeposit_KeepsValuationValue`).
- **Already proven:** account balances through `GetAccountsQuery` (`Db/DefaultSeedDbTests.cs`).
- **Where:** `app/api/WaAccount.Investments.Database/Repositories/OperationRepository.cs`, `app/api/WaAccount.Investments.Tests/Db/`
- **Size:** S · **Track:** Lite
- **Source:** 20261225-phase6-test-migration
