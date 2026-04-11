# WaAccount Invoices Module

This module provides invoice generation and email functionality for the WaAccount system. It follows the principle of separation of concerns and encapsulates all invoice-related business logic.

## Features

- **PDF Invoice Generation**: Create professional PDF invoices using QuestPDF
- **Email Integration**: Send invoices via Resend with template support
- **Google Drive Storage**: Automatically upload invoices to Google Drive with organized folder structure
- **Google Sheets Integration**: Read invoice data directly from Google Sheets
- **Strongly-typed Configuration**: Type-safe configuration management
- **Dependency Injection**: Clean integration with ASP.NET Core DI container

## Configuration

### Development Setup (local.settings.json)

For local development, configure the following settings in the API project's `local.settings.json`:

```json
{
  "Values": {
    "Invoices__Resend__ApiKey": "your-resend-api-key",
    "Invoices__Resend__FromEmail": "invoices@yourdomain.com",
    "Invoices__Resend__FromName": "Your Name",
    "Invoices__Resend__InvoiceTemplateId": "invoice-template-id-guid",
    "Invoices__Resend__ReminderTemplateId": "reminder-template-id-guid",
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "your-google-drive-base-folder-id",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "your-google-sheets-spreadsheet-id",
    "Invoices__GoogleApi__OAuth__ClientId": "your-client-id.apps.googleusercontent.com",
    "Invoices__GoogleApi__OAuth__ClientSecret": "your-client-secret",
    "Invoices__GoogleApi__OAuth__RefreshToken": "your-refresh-token",
    "Invoices__PurchaseNumber": "your-purchase-number",
    "Invoices__RecipientEmail": "recipient@example.com",
    "Invoices__RecipientName": "Recipient Name"
  }
}
```

### Production Deployment

For production, set these environment variables in your Azure Function App:

| Setting Name | Description | Example Value |
|--------------|-------------|---------------|
| `Invoices__Resend__ApiKey` | Resend API key | `re_xyz123...` |
| `Invoices__Resend__FromEmail` | Sender email address | `invoices@yourdomain.com` |
| `Invoices__Resend__FromName` | Sender display name | `Your Company` |
| `Invoices__Resend__InvoiceTemplateId` | Resend invoice template ID | `a1b2c3d4-...` |
| `Invoices__Resend__ReminderTemplateId` | Resend reminder template ID | `e5f6g7h8-...` |
| `Invoices__GoogleApi__ApplicationName` | Google API application name | `WaAccount Invoices` |
| `Invoices__GoogleApi__Drive__BaseFolderId` | Base Google Drive folder ID | `1a2b3c4d5e6f7g8h9i0j` |
| `Invoices__GoogleApi__Sheet__SpreadsheetId` | Google Sheets spreadsheet ID | `1ABC123def456GHI789jkl` |
| `Invoices__GoogleApi__OAuth__ClientId` | OAuth client ID (if using OAuth) | `123.apps.googleusercontent.com` |
| `Invoices__GoogleApi__OAuth__ClientSecret` | OAuth client secret (if using OAuth) | `GOCSPX-...` |
| `Invoices__GoogleApi__OAuth__RefreshToken` | OAuth refresh token (if using OAuth) | `1//09...` |
| `Invoices__GoogleApi__ServiceAccountJson__KeyJson` | Service account JSON (if using service account) | `{"type": "service_account"...}` |
| `Invoices__GoogleApi__ServiceAccountFile__KeyPath` | Service account file path (dev only) | `/path/to/key.json` |
| `Invoices__PurchaseNumber` | Default purchase order number | `6430 0000 0507` |
| `Invoices__RecipientEmail` | Default recipient email | `recipient@example.com` |
| `Invoices__RecipientName` | Default recipient name | `Recipient Name` |

**Note**: Configure only ONE authentication method (OAuth, ServiceAccountJson, or ServiceAccountFile). The system uses them in this priority order.

### Azure CLI Configuration Commands

```bash
# Set Resend configuration
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Resend__ApiKey=your-api-key"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Resend__FromEmail=invoices@yourdomain.com"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Resend__FromName=Your Name"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Resend__InvoiceTemplateId=your-invoice-template-id"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Resend__ReminderTemplateId=your-reminder-template-id"

# Set Google API configuration (unified for Drive and Sheets)
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__ApplicationName=WaAccount Invoices"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__Drive__BaseFolderId=your-folder-id"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__Sheet__SpreadsheetId=your-spreadsheet-id"

# Set OAuth authentication (recommended for personal accounts)
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__OAuth__ClientId=your-client-id"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__OAuth__ClientSecret=your-client-secret"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__OAuth__RefreshToken=your-refresh-token"

# OR set Service Account authentication (recommended for production)
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__GoogleApi__ServiceAccountJson__KeyJson={\"type\":\"service_account\",...}"

# Set default invoice settings
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__PurchaseNumber=6430 0000 0507"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__RecipientEmail=recipient@example.com"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__RecipientName=Recipient Name"
```

## Resend Setup

### 1. Create Resend Account
1. Sign up at [Resend](https://resend.com/)
2. Generate an API key
3. Verify your sending domain
4. Note your API key for configuration

### 2. Email Templates
Email templates are defined and managed inside Resend's dashboard. The application uses these templates for the email body and passes template variables at send time. The sender address and name are configured via `Invoices__Resend__FromEmail` and `Invoices__Resend__FromName`, while the email subject is currently set by `ResendEmailService` in code when sending invoice and reminder emails. The following template variable is passed from the application:
- `{{month}}` - Month name (e.g., "January")

Two templates are required:
- **Invoice template** - Used when sending an invoice with a PDF attachment
- **Reminder template** - Used when the time log is not yet ready

Configure the published template IDs via `Invoices__Resend__InvoiceTemplateId` and `Invoices__Resend__ReminderTemplateId`.

## Google API Setup (Drive & Sheets)

Both Google Drive and Google Sheets use **unified authentication configuration**. You configure authentication once under `Invoices__GoogleApi`, and it's used for both services.

### Authentication Methods

The system supports two authentication methods:

1. **Service Account** (recommended for production and server automation)
2. **OAuth 2.0** (required for personal Google Drive accounts)

**👉 For detailed setup instructions, see [GoogleApiAuth.md](GoogleApiAuth.md)**

The guide covers:
- Step-by-step authentication setup for both methods
- Important limitations and use cases
- Troubleshooting common issues
- Security best practices
- When to use which authentication method

### Quick Configuration Reference

After completing the authentication setup, configure your application:

#### Using Service Account with JSON Key (Production):
```json
{
  "Values": {
    "Invoices__GoogleApi__AuthenticationType": "ServiceAccount",
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__ServiceAccount__JsonKeyPath": "secrets/service-account-key.json",
    "Invoices__GoogleDrive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleSheet__SpreadsheetId": "1DEF456UVW789"
  }
}
```

#### Using Service Account with Inline JSON (Azure Production):
```json
{
  "Values": {
    "Invoices__GoogleApi__AuthenticationType": "ServiceAccount",
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__ServiceAccount__JsonKey": "{\"type\":\"service_account\",\"project_id\":\"your-project\",\"private_key_id\":\"...\",\"private_key\":\"-----BEGIN PRIVATE KEY-----\\n...\\n-----END PRIVATE KEY-----\\n\",\"client_email\":\"your-sa@your-project.iam.gserviceaccount.com\",\"client_id\":\"...\",\"auth_uri\":\"https://accounts.google.com/o/oauth2/auth\",\"token_uri\":\"https://oauth2.googleapis.com/token\"}",
    "Invoices__GoogleDrive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleSheet__SpreadsheetId": "1DEF456UVW789"
  }
}
```

**Note:** For Azure deployments, use `ServiceAccount__JsonKey` (inline JSON string) instead of `ServiceAccount__JsonKeyPath` (file path).

#### Using OAuth 2.0 (Personal Accounts):
```json
{
  "Values": {
    "Invoices__GoogleApi__AuthenticationType": "OAuth",
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__OAuth__ClientId": "123.apps.googleusercontent.com",
    "Invoices__GoogleApi__OAuth__ClientSecret": "GOCSPX-...",
    "Invoices__GoogleApi__OAuth__RefreshToken": "1//09...",
    "Invoices__GoogleDrive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleSheet__SpreadsheetId": "1DEF456UVW789"
  }
}
```

### Folder Structure

Invoices are automatically organized into subfolders:
```
Base Folder/
├── 2025/
│   ├── 2025.01/
│   │   └── Przychód/
│   │       └── Faktura_1_1_2025.pdf
│   ├── 2025.02/
│   │   └── Przychód/
│   │       └── Faktura_1_2_2025.pdf
│   └── ...
├── 2026/
│   └── ...
```

The system automatically creates missing folders in the hierarchy.

---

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
  "invoiceNumber": "INV-001",
  "driveFileId": "1a2b3c4d5e6f7g8h9i0j",
  "driveFileUrl": "https://drive.google.com/file/d/1a2b3c4d5e6f7g8h9i0j/view"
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
│   └── InvoicesOptions.cs  # Main configuration with Resend settings
├── Extensions/            # Dependency injection extensions
│   └── ServiceCollectionExtensions.cs
├── Models/               # Data models
│   ├── Amount.cs
│   └── InvoiceData.cs
├── Services/            # Business logic
│   ├── Email/
│   │   ├── IEmailService.cs
│   │   └── ResendEmailService.cs
│   └── FileGenerator.cs
└── Resources/           # Embedded resources (templates, etc.)
```

### Dependencies
- **QuestPDF**: PDF generation
- **Resend**: Email delivery
- **Microsoft.Extensions.Options**: Configuration binding
- **Microsoft.Extensions.Logging**: Logging

## Security Considerations

1. **API Key Security**: Never commit API keys to source control
2. **Azure Key Vault**: Consider using Key Vault for production secrets
3. **Rate Limiting**: Monitor Resend usage to avoid unexpected costs
4. **Template Validation**: Validate email templates before deployment
5. **Error Handling**: Implement proper error handling for email failures

## Troubleshooting

### Common Issues

1. **"Resend API key is not configured"**
   - Ensure `Invoices__Resend__ApiKey` is set in configuration
   - Verify the configuration path matches exactly

2. **Email not sending**
   - Check Resend API key permissions
   - Verify your sending domain is configured in Resend
   - Check logs for detailed error messages

3. **Template not rendering**
   - Ensure the template is published in Resend
   - Verify template IDs in configuration match the published templates
   - Verify template variable `{{month}}` is used correctly

### Logging

The module uses structured logging. Key log events:
- `LogInformation`: Successful email sends
- `LogError`: Failed email sends with details
- `LogError`: Configuration errors

## Development

### Adding New Email Templates

1. Create and publish a new template in Resend dashboard
2. Add the template ID to `ResendSettings` configuration
3. Create new method in `IEmailService`
4. Implement in `ResendEmailService`

### Testing

For local testing:
1. Set up a Resend account with a test domain
2. Use test email addresses
3. Monitor Resend activity dashboard

## License

This module is part of the WaAccount system. See the main project license for details.