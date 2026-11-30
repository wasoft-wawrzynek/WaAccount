# GitHub Copilot Instructions for WaAccount Project

## General Guidelines

- **Language**: All code, variable names, documentation, and comments must be in English.
- **Documentation**: Do not create new documentation files (*.md) unless explicitly requested. However, update existing documentation files if code changes affect them.
- **Dependency Injection**: Always use dependency injection for service dependencies.
- **Architecture**: WaAccount.Api project should contain only basic API interface handling. All business logic should be encapsulated in dedicated module projects (Invoices, Investments, etc.).

## Code Structure

- **API Types**: Place types exposed in the API interface (request and response) in DTO folders.
- **Constructors**: Use default constructors.
- **Contract Enums**: In API/FE contracts, use enums (not strings) when values come from a known closed set.
- **Nested Fragments**: If a DTO repeats the same group of fields in multiple places, extract that group into a dedicated nested sub-type instead of flattening many parallel properties.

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

## Frontend State Management

- Treat `useRef` as a last resort.
- Prefer state, props, callbacks, and context for passing or reacting to values.
- Use refs only for imperative DOM access or for mutable values that must not trigger rerenders.

## Project Structure

The solution consists of multiple projects:
- **WaAccount.Api**: Azure Functions API endpoints
- **WaAccount.Invoices**: Invoice processing business logic
- **WaAccount.Investments**: Investment tracking business logic
- **WaBookkeep**: Bookkeeping functionality
- **Contract projects**: DTO and interface definitions
- **Database projects**: Data access layer
