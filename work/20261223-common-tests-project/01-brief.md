# Brief: Test project for WaAccount.Common

- **Goal:** `WaAccount.Common` has its own test project, so a change in Common is checked by one suite, and the request middleware is covered.
- **Feeling:** "its tests are scattered, and a change in Common needs a run of every module suite" (deferred item).
- **Audience:** the owner and agents working on the backend; CI.
- **Non-goals:** production code changes; moving the module wiring tests; tests for `ScheduledFunctionsFilter`, `LocalDirectory.Resolve` and the real Google services.
- **Source:** `docs/deferred/common-tests-project.md`

## Edge cases (AI-proposed, user-confirmed)
- Missing, empty or broken `x-ms-client-principal` header → 401, the function does not run.
- Valid header → `UserContext` is filled, the function runs.
- `Common_GetUserRoles` or a non-HTTP trigger without a header → the function runs.
- `InvalidOperationException`, `ArgumentOutOfRangeException`, `JsonException` in an HTTP function → 400 with the message.
- Any other exception in an HTTP function → 500 without details.
- Any exception in a timer function → rethrown.
- Invalid or missing body → 400 with the errors, the function does not run; no validator → untouched.
- Google/NBP switch missing → real service; `true` → fake; second registration → no duplicate.
- A test reveals a bug → report it and add a deferred candidate, no fix here.

## Improvement assessment
- A login header containing `{}` counts as signed in with no user id: deferred candidate (low risk, Azure sets the header).
- `ScheduledFunctionsFilter` and `LocalDirectory.Resolve` have no tests: deferred candidate.
