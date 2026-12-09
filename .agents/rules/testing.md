# Testing rules

Verify commands and the rule on existing tests: `AGENTS.md`.

## TDD
- Red → green → refactor. Red must fail on an assertion, not on compilation.
- Default to fakes, mocks and stubs. Use real Postgres only where it proves something: LINQ→SQL translation, constraints, migrations.

## Scope
- The test scope is declared per task in `03-plan.md`, derived from the touched paths.
- Pure visual UI change: no new test; lint, build and QA before/after screenshots are the evidence.

## Verify
- "Verify" runs all suites of the touched areas, not only the new tests.
- DB tests skipped because the database is unavailable are reported as **not verified**, never as passed.
