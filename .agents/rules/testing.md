# Testing rules

Verify commands and the rule on existing tests: `AGENTS.md`.

## TDD
- Red → green → refactor. Red must fail on an assertion, not on compilation.
- Default to fakes, mocks and stubs. Use real Postgres (`Category=Db`, in the module's `Db/` folder) only where it proves something: migrations, LINQ→SQL translation (GroupBy, aggregates, subquery `Any`/`All`, string comparison, client evaluation), constraints and deletes (unique indexes, FK `Restrict`/`Cascade`), transactions.
- An InMemory test class stays for the logic; add `Category=Db` cases only for the parts above, never a copy of the class. InMemory runs queries as LINQ to objects and enforces no constraint or transaction, so it cannot prove them.
- Never branch on the EF provider in production code. An InMemory setup that reaches a transaction ignores `InMemoryEventId.TransactionIgnoredWarning`.

## Scope
- The test scope is declared per task in `03-plan.md`, derived from the touched paths.
- Pure visual UI change: no new test; lint, build and QA before/after screenshots are the evidence.

## Verify
- "Verify" runs all suites of the touched areas, not only the new tests.
- DB tests skipped because the database is unavailable are reported as **not verified**, never as passed.
