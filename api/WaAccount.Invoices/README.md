# WaAccount Invoices Module

This module provides invoice generation and email functionality for the WaAccount system. It follows the principle of separation of concerns and encapsulates all invoice-related business logic.

## Features

- **PDF Invoice Generation**: Create professional PDF invoices using QuestPDF
- **Email Integration**: Send invoices via SendGrid with template support
- **Strongly-typed Configuration**: Type-safe configuration management
- **Dependency Injection**: Clean integration with ASP.NET Core DI container

## Configuration

### Development Setup (local.settings.json)

For local development, configure the following settings in the API project's `local.settings.json`:

```json
{
  "Values": {
    "Invoices__SendGrid__ApiKey": "your-sendgrid-api-key",
    "Invoices__SendGrid__TemplateId": "your-sendgrid-template-id",
    "Invoices__SendGrid__FromEmail": "noreply@yourdomain.com",
    "Invoices__SendGrid__FromName": "Your Company Name",
    "Invoices__SendGrid__DefaultRecipientEmail": "test@example.com",
    "Invoices__SendGrid__DefaultRecipientName": "Test Recipient"
  }
}
```

### Production Deployment

For production, set these environment variables in your Azure Function App:

| Setting Name | Description | Example Value |
|--------------|-------------|---------------|
| `Invoices__SendGrid__ApiKey` | SendGrid API key | `SG.xyz123...` |
| `Invoices__SendGrid__TemplateId` | SendGrid template ID | `d-1234567890abcdef` |
| `Invoices__SendGrid__FromEmail` | Sender email address | `noreply@yourcompany.com` |
| `Invoices__SendGrid__FromName` | Sender display name | `Your Company Name` |
| `Invoices__SendGrid__DefaultRecipientEmail` | Default recipient email | `admin@yourcompany.com` |
| `Invoices__SendGrid__DefaultRecipientName` | Default recipient name | `Admin` |

### Azure CLI Configuration Commands

```bash
# Set Invoices configuration
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__ApiKey=your-api-key"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__TemplateId=your-template-id"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__FromEmail=noreply@yourcompany.com"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__FromName=Your Company Name"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__DefaultRecipientEmail=admin@yourcompany.com"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__DefaultRecipientName=Admin"
```

## SendGrid Setup

### 1. Create SendGrid Account
1. Sign up at [SendGrid](https://sendgrid.com/)
2. Generate an API key with "Mail Send" permissions
3. Note your API key for configuration

### 2. Create Email Template
Create a dynamic template in SendGrid with the following template variables:
- `{{recipient_name}}` - Recipient's name
- `{{invoice_number}}` - Invoice number
- `{{invoice_date}}` - Invoice date (YYYY-MM-DD format)
- `{{amount}}` - Invoice amount

### 3. Template Example
```html
<h2>Invoice {{invoice_number}}</h2>
<p>Dear {{recipient_name}},</p>
<p>Please find attached your invoice dated {{invoice_date}} for the amount of {{amount}}.</p>
<p>Thank you for your business!</p>
```

## Usage

### Integration in Other Projects

Add the Invoices module to your Azure Functions project:

```csharp
// In Program.cs
builder.Services.AddInvoices(builder.Configuration);
```

### Using Services

#### Generate PDF Invoice
```csharp
public class MyFunction
{
    private readonly IFileGenerator _fileGenerator;

    public MyFunction(IFileGenerator fileGenerator)
    {
        _fileGenerator = fileGenerator;
    }

    public async Task<byte[]> GenerateInvoice(InvoiceData invoiceData)
    {
        return await _fileGenerator.GeneratePdfAsync(invoiceData);
    }
}
```

#### Send Invoice Email
```csharp
public class MyFunction
{
    private readonly IEmailService _emailService;

    public MyFunction(IEmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task<bool> SendInvoice(InvoiceData invoice, byte[] pdfBytes)
    {
        return await _emailService.SendInvoiceEmailAsync(
            "customer@example.com",
            "Customer Name",
            invoice,
            pdfBytes
        );
    }
}
```

## API Endpoints

### Send Invoice Email
**Endpoint:** `POST /api/SendInvoice`

**Request Body:**
```json
{
  "invoiceData": {
    "invoiceNumber": "INV-001",
    "invoiceDate": "2025-10-16T00:00:00Z",
    "amount": {
      "value": 100.00,
      "currency": "USD"
    },
    "customerName": "John Doe",
    "customerEmail": "john@example.com"
  },
  "recipientEmail": "customer@example.com",
  "recipientName": "Customer Name"
}
```

**Response (Success):**
```json
{
  "message": "Invoice sent successfully",
  "recipientEmail": "customer@example.com",
  "invoiceNumber": "INV-001"
}
```

**Response (Error):**
```json
{
  "message": "Failed to send invoice email"
}
```

## Architecture

### Project Structure
```
WaAccount.Invoices/
├── Configuration/          # Configuration classes
│   └── InvoicesOptions.cs  # Main configuration with SendGrid settings
├── Extensions/            # Dependency injection extensions
│   └── ServiceCollectionExtensions.cs
├── Models/               # Data models
│   ├── Amount.cs
│   └── InvoiceData.cs
├── Services/            # Business logic
│   ├── Email/
│   │   ├── IEmailService.cs
│   │   └── SendGridEmailService.cs
│   └── FileGenerator.cs
└── Resources/           # Embedded resources (templates, etc.)
```

### Dependencies
- **QuestPDF**: PDF generation
- **SendGrid**: Email delivery
- **Microsoft.Extensions.Options**: Configuration binding
- **Microsoft.Extensions.Logging**: Logging

## Security Considerations

1. **API Key Security**: Never commit API keys to source control
2. **Azure Key Vault**: Consider using Key Vault for production secrets
3. **Rate Limiting**: Monitor SendGrid usage to avoid unexpected costs
4. **Template Validation**: Validate email templates before deployment
5. **Error Handling**: Implement proper error handling for email failures

## Troubleshooting

### Common Issues

1. **"SendGrid API key is not configured"**
   - Ensure `Invoices__SendGrid__ApiKey` is set in configuration
   - Verify the configuration path matches exactly

2. **Email not sending**
   - Check SendGrid API key permissions
   - Verify template ID exists in SendGrid
   - Check logs for detailed error messages

3. **Template not rendering**
   - Ensure template variables match exactly (case-sensitive)
   - Verify template is published in SendGrid

### Logging

The module uses structured logging. Key log events:
- `LogInformation`: Successful email sends
- `LogError`: Failed email sends with details
- `LogError`: Configuration errors

## Development

### Adding New Email Templates

1. Create template in SendGrid
2. Add template ID to configuration
3. Create new method in `IEmailService`
4. Implement in `SendGridEmailService`

### Testing

For local testing:
1. Set up a test SendGrid account
2. Use test email addresses
3. Monitor SendGrid activity dashboard

## License

This module is part of the WaAccount system. See the main project license for details.