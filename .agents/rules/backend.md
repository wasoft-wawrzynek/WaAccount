# Backend rules (.NET / C#)

Also load `general.md` and `testing.md`.

## Architecture
- A module (`WaAccount.<Module>` + `.Database`) is a self-contained component. It owns its HTTP functions (`Functions/`), business logic, DTOs, persistence and DI registration (`Add<Module>`, `Run<Module>`).
- `WaAccount.Api` and `WaAccount.Schedules` are hosts. They only compose modules and the shared pipeline and hold no business logic. `WaAccount.Api` keeps only cross-module endpoints (`/ping`, `/auth/roles`).
- Timer functions live in `WaAccount.Schedules/Functions` (one class per module) and only call module services.
- Modules never reference each other. Shared code goes to `WaAccount.Common`, and cross-module reactions go through MediatR notifications defined there (e.g. `UserAuthenticatedNotification`).
- Google Drive and Sheets clients live in `WaAccount.Common/Google/` (options, credential and service factories, fakes) and take ids explicitly; modules build their domain services on top (`InvoiceStorage`, `YearSummaryWriter`). Don't add Google packages or `GoogleApiOptions` to a module. Google SDK `Request` types are allowed only in the Sheets formatting method.
- A new external service gets its own `ExternalServices__<Service>__UseFake` switch (missing = real) and a fake in the same change, and `app/local-stack/dev-up.ps1` forces it to `true`. Fakes write under `.local/outbox/` or return deterministic data.
- Always use dependency injection for service dependencies.
- Request and response types exposed by the API live in the module's `Dto/` folder.

## C# style
- Use modern C# features and .NET best practices; nullable reference types are enabled.
- async/await for all I/O.
- PascalCase for methods, classes and properties; camelCase for locals and parameters.
- Primary constructors: use the parameters directly. No redundant fields such as `private readonly IService _service = service;`.
- Keep a method signature on one line while it fits in 200 characters; do not split arguments across lines.
- Add XML documentation comments to public methods of interfaces.
- An interface with a single production implementation (fakes and test doubles don't count) and about 5 methods or fewer lives in that class's file, above the class; larger interfaces or ones with several implementations get their own file.

## Logging
- Log every error with enough detail to diagnose it.
- Log success only for the results of the most important operations.
- Keep log messages concise and meaningful.
