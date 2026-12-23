# Decisions (append-only)

- 2026-12-23 Track Lite approved: clear intent, no UI.
- 2026-12-23 Branch `feature/common-tests-project`, made from `feature/agentic-workspace`: Lite work gets its own branch.
- 2026-12-23 Skipped ux: no UI change.
- 2026-12-23 Scope: move existing tests, then a separate task adds middleware and fake-switch tests: every API request passes through the middleware.
- 2026-12-23 `ScheduledFunctionsFilter` and `LocalDirectory.Resolve` tests are deferred candidates: outside the agreed scope.
- 2026-12-23 `WaAccount.Common.Tests` does not reference `WaAccount.TestSupport`: that project pulls in every module.
