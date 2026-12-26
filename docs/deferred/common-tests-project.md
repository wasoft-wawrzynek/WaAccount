# Test project for WaAccount.Common

- **Why:** there is no `WaAccount.Common.Tests`. Common code (fakes, Google Drive/Sheets seam, external-service switches) is tested from module test projects, so its tests are scattered, and a change in Common needs a run of every module suite.
- **Where:** `app/api/WaAccount.Common/`, new `app/api/WaAccount.Common.Tests/`, tests now in `app/api/WaAccount.{Invoices,Degiro,Investments}.Tests`
- **Also untested:** the request middleware, the Google/NBP fake switches, `ScheduledFunctionsFilter` and `LocalDirectory.Resolve`.
- **Findings:** do not reference `WaAccount.TestSupport` (it pulls in every module). Middleware tests need a fake `FunctionContext`; the worker's `IFunctionBindingsFeature` is internal, so create it by reflection (`DispatchProxy`; worked in a spike).
- **Size:** S · **Track:** Lite
- **Source:** 20261203-phase2-local-stack, 20261223-common-tests-project (planned, abandoned before any code)
