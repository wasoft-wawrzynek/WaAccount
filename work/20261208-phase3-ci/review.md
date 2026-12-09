# Review: Phase 3 – CI

Scope: commits `e6d35a8..6a18c98` (T1–T7) against `brief.md` and `plan.md`. Every task in the plan is done, and nothing outside it was added.

## Runs
| Suite | Command | Result |
|---|---|---|
| Backend, Db required | `dotnet test WaAccount.Api.sln` with `WAACCOUNT_TEST_DB` on Docker Postgres + `WAACCOUNT_TEST_DB_REQUIRED=true` | passed: 415 (Invoices 132, Degiro 55, Investments 77, Mortgage 151), 0 skipped |
| Backend, Db required, no server | `dotnet test WaAccount.Degiro.Tests --filter Category=Db`, server on port 1 | failed as intended: `InvalidOperationException` "Cannot reach Postgres … WAACCOUNT_TEST_DB_REQUIRED is true" |
| Frontend (Node 22.13.1) | `npm ci`, `npm run lint`, `npm test`, `npm run build` | passed: lint clean, 26/26, build ok |
| E2E smoke | `dev-up.ps1 -Seed default -WithSchedules` (4 timers listed), `npm run e2e`, `dev-down.ps1` | passed 1/1 on Windows |
| Work hygiene | `scripts/check-work.ps1` | passed (2 threads) |
| GitHub workflows on Linux, `db-backup.yml` against PROD and Drive | – | not verified: the branch is not pushed, so no PR run exists yet. `db-backup.yml` cannot run before merge (see Findings) |

## Click-through
- No UI change in this thread → n/a. The e2e run above opened all four modules on the `default` seed.

## Findings
- minor `.github/workflows/db-backup.yml:6` `workflow_dispatch` and `schedule` only work once the file is on `main` (`gh workflow list` does not show it; no runs). The owner's manual check can only happen after the merge, not before verify as `state.md` assumed. It must happen before 1 January, when the first scheduled run is due. At Close, move the check to the parent thread's open user checks.
- minor `.github/workflows/pr-e2e-tests.yml:6`, `pr-frontend-tests.yml:6`, `pr-backend-tests.yml:6` The path filters leave out the workflow file itself, and for e2e also `scripts/dev-*.ps1` and `docker-compose.yml`. A PR that changes only those files does not run the check it changes.
- minor `docs/sdlc.md:26` "none closed or stale": a stale thread only produces a warning; it does not fail the check (`scripts/check-work.ps1`, `plan.md`).
- Edge cases from `brief.md` checked in code: backup failure fails the job and cleanup runs only after the upload; the dump never becomes an artifact and is never printed; cleanup matches the name pattern only; Db tests fail in CI and skip locally; the e2e report artifact is kept 14 days; umbrella front matter is accepted; concurrency on e2e and backup.
- Improvement assessment: the two path-filter and wording findings above. Nothing else found.

## Deferred candidates
- Deploy workflows use outdated actions (`checkout@v3`, `setup-dotnet@v1`, `azure/login@v1`, `appservice-settings@v1`); from `brief.md`.
- Path filters (finding 2), if it is not fixed in this thread.
- Branch protection for `main` (T7): already covered by #65 §3, so not a new item.
