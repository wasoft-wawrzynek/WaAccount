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

**Next step:** Analyst finishes the grill (open: move existing tests only, or also cover untested Common code such as the middleware; module wiring tests stay or move), then writes `01-brief.md` and, as Architect, `03-plan.md` in the same session.

**Findings so far:**
- Move candidates: `FakeGoogleDriveServiceTests` (except `InvoiceStorage_OnFakeDrive_FindsTheUploadedInvoice`, which needs Invoices types), `FakeGoogleSheetServiceTests`, `FakeNbpExchangeRateClientTests`, `NbpExchangeRateClientTests`, `WarsawTimeTests`.
- The three `*ExternalServicesWiringTests` call `Add<Module>`, so they cannot move as they are.
- `TempLocalDirectory` is also used by `FakeEmailServiceTests` (Invoices).
