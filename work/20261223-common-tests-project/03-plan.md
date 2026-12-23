# Plan: Test project for WaAccount.Common

Brief: `01-brief.md`. UX: skipped.

## Decisions
- `WaAccount.Common.Tests` references only `WaAccount.Common` – `WaAccount.TestSupport` pulls in `LocalSeed` and with it every module, which would undo the goal.
- `TempLocalDirectory` is copied, not shared – about 10 lines, still needed by `FakeEmailServiceTests` in Invoices; sharing would need another project.
- Tests move with only namespace and `using` changes – the existing-tests rule; the total case count proves nothing got lost.
- `InvoiceStorage_OnFakeDrive_FindsTheUploadedInvoice` stays in Invoices, in its own class – it tests an Invoices service.
- Module wiring tests stay – they prove each module's `Add<Module>`.
- Middleware tests use a small fake `FunctionContext` with hand-written request/response classes – checked in a spike: a 401 and a 400 test pass against the real middleware. The worker's `IFunctionBindingsFeature` is internal, so the fake creates it by reflection (`DispatchProxy`); a package upgrade that renames it breaks the tests, not the app.
- T2 tests describe existing behaviour, so there is no natural red – each group is proven by breaking the middleware temporarily, seeing an assertion fail, and reverting.

## Contracts
- none

## Tasks
### T1 Create the project and move the tests
- **Goal:** Common's existing tests run from `WaAccount.Common.Tests`.
- **Files:** add `app/api/WaAccount.Common.Tests/` (csproj, `Fakes/TempLocalDirectory.cs`) and its entry in `WaAccount.Api.sln`; move `FakeGoogleSheetServiceTests`, `FakeGoogleDriveServiceTests` (Invoices), `FakeNbpExchangeRateClientTests` (Degiro), `NbpExchangeRateClientTests`, `WarsawTimeTests` (Investments); add `WaAccount.Invoices.Tests/Fakes/InvoiceStorageOnFakeDriveTests.cs`; update the layout line in `docs/sdlc.md` and `AGENTS.md`; delete `docs/deferred/common-tests-project.md` and its index line.
- **Test scope:** Common, Invoices, Degiro, Investments suites; the sum of test cases before and after is equal. Solution build.

### T2 Cover the middleware and the fake switches
- **Goal:** every edge case in the brief has a test.
- **Files:** add in `app/api/WaAccount.Common.Tests/`: `Middleware/{SwaAuthentication,ExceptionHandling,RequestValidation}MiddlewareTests.cs`, `Middleware/TestSupport/` (fake context, request, response), `Extensions/{GoogleApi,NbpExchangeRateClient}RegistrationTests.cs`.
- **Test scope:** Common suite; no other project is touched.

## Tidy-first
- none

## Module health / improvements
- Common is healthy: small classes, clear seams. Its middleware is hard to test only because of the worker SDK's internal type.
- `FixedTimeProvider` exists in three test files; after T1 one copy moves along with `WarsawTimeTests`. Not worth a shared project.
- Deferred candidates: see `01-brief.md`.
