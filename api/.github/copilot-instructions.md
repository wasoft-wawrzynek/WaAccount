# GitHub Copilot Instructions for WaAccount Project

## General Guidelines

- **Language**: All code, variable names, documentation, and comments must be in English.
- **Documentation**: Do not create new documentation files (*.md) unless explicitly requested. However, update existing documentation files if code changes affect them.
- **Dependency Injection**: Always use dependency injection for service dependencies.
- **Architecture**: WaAccount.Api project should contain only basic API interface handling. All business logic should be encapsulated in dedicated module projects (Invoices, Investments, etc.).

## Code Structure

- **API Types**: Place types exposed in the API interface (request and response) in DTO folders.
- **Constructors**: Use default constructors.
- **Primary Constructors**: When using C# primary constructors, use the parameters directly without creating redundant private fields. Do not write `private readonly IService _service = service;` - just use `service` directly in the class.
- **Method Signatures**: Keep method signatures on a single line as long as they don't exceed 200 characters. Avoid splitting arguments across multiple lines.

## .NET & C# Best Practices

- Use C# modern features and .NET best practices
- Use async/await for I/O operations
- Prefer nullable reference types
- Use PascalCase for methods, classes, and properties
- Use camelCase for local variables and parameters

## Logging

- **Errors**: Log all types of errors with appropriate detail.
- **Success Cases**: Log only the results of the most important operations to avoid cluttering the code.
- Keep logging concise and meaningful.

## Comments and Documentation

- **Public Interface Methods**: Add XML documentation comments to public methods in interfaces.
- **Code Comments**: Do not add comments explaining single lines of logic. Code should be self-explanatory.
- Keep comments meaningful and focused on "why" rather than "what".

## Project Structure

The solution consists of multiple projects:
- **WaAccount.Api**: Azure Functions API endpoints
- **WaAccount.Invoices**: Invoice processing business logic
- **WaAccount.Investments**: Investment tracking business logic
- **WaBookkeep**: Bookkeeping functionality
- **Contract projects**: DTO and interface definitions
- **Database projects**: Data access layer