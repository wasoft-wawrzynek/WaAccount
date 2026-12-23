---
thread: 20261223-common-tests-project
track: Lite
branch: feature/common-tests-project
stage: discovery
status: in-progress
updated: 2026-12-23
---

# State

**Intent:** test project for `WaAccount.Common` (`docs/deferred/common-tests-project.md`).

**Next step:** user confirms the proposed edge cases below; then the Analyst writes `01-brief.md` and, as Architect, `03-plan.md` in the same session.

**Findings so far:**
- Move candidates: `FakeGoogleDriveServiceTests` (except `InvoiceStorage_OnFakeDrive_FindsTheUploadedInvoice`, which needs Invoices types), `FakeGoogleSheetServiceTests`, `FakeNbpExchangeRateClientTests`, `NbpExchangeRateClientTests`, `WarsawTimeTests`.
- The three `*ExternalServicesWiringTests` call `Add<Module>`, so they cannot move as they are.
- `TempLocalDirectory` is also used by `FakeEmailServiceTests` (Invoices).
- The auth, exception and validation middleware and the Google/NBP switches have no direct tests.
- Open for the plan: check that `FunctionContext`, `HttpRequestData` and `GetInvocationResult` can be faked in a unit test.

**Proposed edge cases (not confirmed):**
- Sign-in: missing, empty or broken `x-ms-client-principal` header gives 401 and the function does not run; a valid header fills `UserContext`; `Common_GetUserRoles` and non-HTTP triggers pass without a header.
- Errors: `InvalidOperationException`, `ArgumentOutOfRangeException` and `JsonException` give 400 with the message; anything else gives 500 without details; a timer function rethrows.
- Validation: an invalid or missing body gives 400 with the errors and the function does not run; a function without a validator is untouched.
- Switches: missing gives the real service, `true` the fake; a second registration adds no duplicate.
- A test that reveals a bug: no fix in this thread, report it and add a deferred candidate.
