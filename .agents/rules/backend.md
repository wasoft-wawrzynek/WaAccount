# Backend rules (.NET / C#)

Also load `general.md` and `testing.md`.

## Architecture
- `WaAccount.Api` handles only the HTTP interface; business logic lives in the module projects (Invoices, Investments, …).
- Always use dependency injection for service dependencies.
- Request and response types exposed by the API live in the module's `Dto/` folder.

## C# style
- Use modern C# features and .NET best practices; nullable reference types are enabled.
- async/await for all I/O.
- PascalCase for methods, classes and properties; camelCase for locals and parameters.
- Primary constructors: use the parameters directly. No redundant fields such as `private readonly IService _service = service;`.
- Keep a method signature on one line while it fits in 200 characters; do not split arguments across lines.
- Add XML documentation comments to public methods of interfaces.

## Logging
- Log every error with enough detail to diagnose it.
- Log success only for the results of the most important operations.
- Keep log messages concise and meaningful.
