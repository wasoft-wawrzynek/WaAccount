# Test project for WaAccount.Common

- **Why:** there is no `WaAccount.Common.Tests`. Common code (fakes, Google Drive/Sheets seam, external-service switches) is tested from module test projects, so its tests are scattered, and a change in Common needs a run of every module suite.
- **Where:** `app/api/WaAccount.Common/`, new `app/api/WaAccount.Common.Tests/`, tests now in `app/api/WaAccount.{Invoices,Degiro,Investments}.Tests`
- **Size:** S · **Track:** Lite
- **Source:** 20261203-phase2-local-stack
