# WaAccount API

This Azure Functions API serves as an aggregator and interface layer for the WaAccount system. It follows the principle of separation of concerns, where the API project acts purely as an HTTP interface without containing business logic.

## Architecture Principles

### Separation of Concerns
- **API Project (`WaAccount.Api`)**: Contains only HTTP functions and routing logic
- **Feature Projects**: Contain all business logic, services, and configurations
- **Contract Projects**: Define data models and interfaces shared between projects

### Project Structure
```
WaAccount.Api/              # HTTP interface layer
├── Functions/              # Azure Functions (HTTP endpoints)
├── Program.cs             # Application startup and DI container setup
└── README.md              # This file

WaAccount.Invoices/         # Invoice feature implementation
├── Services/              # Business logic services
├── Configuration/         # Feature-specific configuration
├── Extensions/            # Dependency injection setup
└── README.md              # Feature-specific documentation

WaAccount.Invoices.Contract/ # Shared contracts and models
└── InvoiceData.cs         # Data transfer objects
```

## Features

### Invoices Module
The Invoices module provides PDF generation and email functionality for invoices.

**Endpoints:**
- `POST /api/SendInvoice` - Generate and send invoice via email

**Documentation:** See [Invoices README](../WaAccount.Invoices/README.md) for detailed configuration and usage.

## Development Setup

### Prerequisites
- .NET 9.0
- Azure Functions Core Tools
- Visual Studio or VS Code

### Local Development
1. Clone the repository
2. Configure feature-specific settings (see individual feature README files)
3. Run the function app:
   ```bash
   func start
   ```

### Configuration
Each feature module manages its own configuration. The API project simply aggregates these configurations through extension methods.

Example in `Program.cs`:
```csharp
builder.Services.AddInvoices(builder.Configuration);
```

## Adding New Features

1. Create a new feature project (e.g., `WaAccount.NewFeature`)
2. Implement business logic and services in the feature project
3. Create an extension method for dependency injection setup
4. Add Azure Functions in the API project that delegate to feature services
5. Update this README with links to feature documentation

## Deployment

### Local Testing
```bash
func start --port 7071
```

### Azure Deployment
Each feature may require specific Azure resources and configuration. Refer to individual feature documentation for deployment requirements.

### Database migrations
- Degiro database migrations are executed in the CI/CD release workflow (`.github/workflows/deploy-swa.yml`).
- Runtime startup migration is controlled by the `RunMigrations` flag (read from configuration values, e.g. `local.settings.json` -> `Values`).
- `RunMigrations=true` -> migrations run on app startup (`RunDegiro`).
- `RunMigrations=false` or missing key -> migrations are skipped on startup (recommended for cloud runtime).

Example (`local.settings.json`):
```json
{
   "Values": {
      "RunMigrations": "true"
   }
}
```

## Documentation Links

- [Invoices Feature Documentation](../WaAccount.Invoices/README.md)
- [Azure Functions Documentation](https://docs.microsoft.com/en-us/azure/azure-functions/)

## Support

For feature-specific issues, refer to the respective feature's README file. For API-level issues or questions about the overall architecture, please create an issue in the repository.