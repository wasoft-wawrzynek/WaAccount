# Test project for WaAccount.Common

- **Why:** there is no `WaAccount.Common.Tests`. Common code (fakes, Google Drive/Sheets seam, external-service switches) is tested from module test projects, so its tests are scattered, and a change in Common needs a run of every module suite.
- **Where:** `api/WaAccount.Common/`, new `api/WaAccount.Common.Tests/`, tests now in `api/WaAccount.{Invoices,Degiro,Investments}.Tests`
- **Size:** S · **Track:** Lite
- **Source:** 20261203-phase2-local-stack
