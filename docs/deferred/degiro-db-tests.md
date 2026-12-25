# Postgres tests for Degiro import deduplication

- **Why:** the import's last guard against duplicates is the unique filtered index `IX_Transactions_UserId_ImportKey`; `TransactionRepository.AddAsync` turns its `PostgresException` into `DuplicateTransactionException`, which the import counts as a skipped row. InMemory has neither the index nor `PostgresException`, so `ImportTestHarness` never reaches that path: a renamed index or a changed Npgsql exception would turn a duplicate into a row error, and no test would notice.
- **Cases** (`Category=Db`, in `WaAccount.Degiro.Tests/Db/`):
  1. A second `TransactionRepository.AddAsync` with the same user and `ImportKey` throws `DuplicateTransactionException`; two transactions with a null `ImportKey` both save (the index filter).
  2. The same CSV imported twice through `ImportFromCsvCommandHandler` skips every row the second time (`GetExistingImportKeysAsync` translates the list `Contains`).
- **Stays InMemory:** `ExchangeRateServiceTests` (plain where/order query; date handling was not chosen as a criterion), the rest of `TransactionImportFlowTests`.
- **Where:** `app/api/WaAccount.Degiro.Database/Repositories/TransactionRepository.cs`, `app/api/WaAccount.Degiro.Tests/Db/`
- **Size:** S · **Track:** Lite
- **Source:** 20261225-phase6-test-migration
