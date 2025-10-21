# WaAccount Invoices Module

This module provides invoice generation and email functionality for the WaAccount system. It follows the principle of separation of concerns and encapsulates all invoice-related business logic.

## Features

- **PDF Invoice Generation**: Create professional PDF invoices using QuestPDF
- **Email Integration**: Send invoices via SendGrid with template support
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
    "Invoices__SendGrid__ApiKey": "your-sendgrid-api-key",
    "Invoices__SendGrid__TemplateId": "your-sendgrid-template-id",
    "Invoices__SendGrid__FromEmail": "noreply@yourdomain.com",
    "Invoices__SendGrid__FromName": "Your Company Name",
    "Invoices__GoogleDrive__ServiceAccountKeyPath": "path/to/service-account-key.json",
    "Invoices__GoogleDrive__BaseFolderId": "your-google-drive-base-folder-id",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices"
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
| `Invoices__GoogleDrive__ServiceAccountKeyJson` | Service account JSON (production) | `{"type": "service_account"...}` |
| `Invoices__GoogleDrive__ServiceAccountKeyPath` | Service account file path (dev) | `/path/to/key.json` |
| `Invoices__GoogleDrive__BaseFolderId` | Base Google Drive folder ID | `1a2b3c4d5e6f7g8h9i0j` |
| `Invoices__GoogleDrive__ApplicationName` | Application name | `WaAccount Invoices` |
| `Invoices__GoogleSheet__SpreadsheetId` | Google Sheets spreadsheet ID | `1ABC123def456GHI789jkl` |
| `Invoices__GoogleSheet__ServiceAccountKeyPath` | Service account file path (dev) | `/path/to/key.json` |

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

## Google Drive Setup

### 1. Create Google Cloud Project
1. Go to [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select existing one
3. Enable the Google Drive API for your project

### 2. Create Service Account
1. Navigate to "IAM & Admin" > "Service Accounts"
2. Click "Create Service Account"
3. Provide a name and description
4. Click "Create and Continue"
5. Skip role assignment (optional)
6. Click "Done"

### 3. Generate Service Account Key
1. Click on your newly created service account
2. Go to the "Keys" tab
3. Click "Add Key" > "Create new key"
4. Select "JSON" format
5. Download the key file
6. Store it securely (never commit to version control)

### 4. Create and Configure Google Shared Drive
1. **Create Shared Drive**
   - Go to Google Drive > "Shared drives" > "New"
   - Name it: "WaAccount Invoices"
   - Click "Create"

2. **Add Service Account**
   - Open the shared drive
   - Click "Manage members" (people icon)
   - Add the service account email (from the JSON key file)
   - Grant "Content manager" or "Manager" permissions
   - Uncheck "Notify people"
   - Click "Send"

3. **Get Shared Drive ID**
   - Click on the shared drive name
   - Copy the ID from the URL: `https://drive.google.com/drive/folders/SHARED_DRIVE_ID`

### 5. Configuration
- **Development**: Set `ServiceAccountKeyPath` to the JSON file path
- **Production**: Set `ServiceAccountKeyJson` to the entire JSON content as a string
- **Shared Drive**: Set `BaseFolderId` to your shared drive ID (not a regular folder ID)

### 6. Dynamic Folder Structure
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

## Google Sheets Setup

**NEW FEATURE!** Read invoice data directly from Google Sheets instead of passing it in the request body.

### Quick Start

See **[GoogleSheetService_QuickStart.md](GoogleSheetService_QuickStart.md)** for immediate setup.

### Detailed Documentation

- **[GoogleSheetServiceGuide.md](GoogleSheetServiceGuide.md)** - Complete API documentation
- **[GoogleSheetIntegration_README.md](GoogleSheetIntegration_README.md)** - Integration guide with examples
- **[InvoiceFromSheetFunctions.cs.example](../WaAccount.Api/Functions/Invoices/InvoiceFromSheetFunctions.cs.example)** - Azure Functions example

### Configuration

Add Google Sheets configuration (can use same credentials as Google Drive if on the same account):

```json
{
  "Invoices": {
    "GoogleSheet": {
      "SpreadsheetId": "1ABC123def456GHI789jkl",
      "OAuth": {
        "ClientId": "same-as-drive",
        "ClientSecret": "same-as-drive",
        "RefreshToken": "same-as-drive"
      }
    }
  }
}
```

### Usage Example

```csharp
public class InvoiceService
{
    private readonly IGoogleSheetService _sheetService;

    public async Task<string?> GetInvoiceNumber()
    {
        // Read from cell A1 in "Invoices" sheet
        return await _sheetService.GetCellValueAsync("Invoices", "A1");
    }
}
```

See example files for complete integration scenarios.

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