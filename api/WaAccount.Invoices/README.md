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
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "your-google-drive-base-folder-id",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "your-google-sheets-spreadsheet-id",
    "Invoices__GoogleApi__OAuth__ClientId": "your-client-id.apps.googleusercontent.com",
    "Invoices__GoogleApi__OAuth__ClientSecret": "your-client-secret",
    "Invoices__GoogleApi__OAuth__RefreshToken": "your-refresh-token",
    "Invoices__Default__PurchaseNumber": "your-purchase-number",
    "Invoices__Default__RecipientEmail": "recipient@example.com",
    "Invoices__Default__RecipientName": "Recipient Name"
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
| `Invoices__GoogleApi__ApplicationName` | Google API application name | `WaAccount Invoices` |
| `Invoices__GoogleApi__Drive__BaseFolderId` | Base Google Drive folder ID | `1a2b3c4d5e6f7g8h9i0j` |
| `Invoices__GoogleApi__Sheet__SpreadsheetId` | Google Sheets spreadsheet ID | `1ABC123def456GHI789jkl` |
| `Invoices__GoogleApi__OAuth__ClientId` | OAuth client ID (if using OAuth) | `123.apps.googleusercontent.com` |
| `Invoices__GoogleApi__OAuth__ClientSecret` | OAuth client secret (if using OAuth) | `GOCSPX-...` |
| `Invoices__GoogleApi__OAuth__RefreshToken` | OAuth refresh token (if using OAuth) | `1//09...` |
| `Invoices__GoogleApi__ServiceAccountJson__KeyJson` | Service account JSON (if using service account) | `{"type": "service_account"...}` |
| `Invoices__GoogleApi__ServiceAccountFile__KeyPath` | Service account file path (dev only) | `/path/to/key.json` |
| `Invoices__Default__PurchaseNumber` | Default purchase order number | `6430 0000 0507` |
| `Invoices__Default__RecipientEmail` | Default recipient email | `recipient@example.com` |
| `Invoices__Default__RecipientName` | Default recipient name | `Recipient Name` |

**Note**: Configure only ONE authentication method (OAuth, ServiceAccountJson, or ServiceAccountFile). The system uses them in this priority order.

### Azure CLI Configuration Commands

```bash
# Set SendGrid configuration
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__ApiKey=your-api-key"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__TemplateId=your-template-id"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__FromEmail=noreply@yourcompany.com"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__SendGrid__FromName=Your Company Name"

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
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Default__PurchaseNumber=6430 0000 0507"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Default__RecipientEmail=recipient@example.com"
az functionapp config appsettings set --name your-function-app --resource-group your-resource-group --settings "Invoices__Default__RecipientName=Recipient Name"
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

## Google API Setup (Drive & Sheets)

Both Google Drive and Google Sheets now use **unified authentication configuration**. You configure authentication once under `Invoices__GoogleApi`, and it's used for both services.

### Authentication Methods

The system supports three authentication methods (choose ONE):

1. **OAuth 2.0** (recommended for personal accounts)
2. **Service Account with JSON** (recommended for production)
3. **Service Account with File** (for local development)

See **[GoogleDriveOAuthSetup.md](GoogleDriveOAuthSetup.md)** for detailed OAuth setup instructions.

### 1. Create Google Cloud Project

1. Go to [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select existing one
3. Enable **Google Drive API** and **Google Sheets API** for your project

### 2. Configure Authentication

Choose one of the following methods:

#### Option A: OAuth 2.0 (Recommended for Personal Accounts)

Follow the detailed guide in **[GoogleDriveOAuthSetup.md](GoogleDriveOAuthSetup.md)**.

Quick summary:
1. Configure OAuth Consent Screen
2. Create OAuth 2.0 Client ID
3. Generate refresh token using the authorization flow
4. Add credentials to configuration

#### Option B: Service Account (Recommended for Production)

1. Navigate to "IAM & Admin" > "Service Accounts"
2. Click "Create Service Account"
3. Provide a name and description
4. Generate a JSON key
5. For production: Store JSON content in `Invoices__GoogleApi__ServiceAccountJson__KeyJson`
6. For development: Store file path in `Invoices__GoogleApi__ServiceAccountFile__KeyPath`

### 3. Configure Google Drive

1. **Create Shared Drive** (or use a regular folder)
   - Go to Google Drive > "Shared drives" > "New"
   - Name it: "WaAccount Invoices"
   - Click "Create"

2. **Add Authentication Credentials**
   - For OAuth: The folder must be in your personal Drive or a Shared Drive you have access to
   - For Service Account: Share the folder with the service account email

3. **Get Folder ID**
   - Open the folder
   - Copy the ID from the URL: `https://drive.google.com/drive/folders/FOLDER_ID`
   - Set `Invoices__GoogleApi__Drive__BaseFolderId` to this value

### 4. Configure Google Sheets

1. **Create or Open Spreadsheet**
   - Create a new Google Sheet or open existing one
   - Structure your data according to your invoice needs

2. **Share with Authentication Credentials**
   - For OAuth: The spreadsheet must be accessible by your Google account
   - For Service Account: Share the spreadsheet with the service account email

3. **Get Spreadsheet ID**
   - Copy the ID from the URL: `https://docs.google.com/spreadsheets/d/SPREADSHEET_ID/edit`
   - Set `Invoices__GoogleApi__Sheet__SpreadsheetId` to this value

### 5. Configuration Examples

**Using OAuth 2.0:**
```json
{
  "Values": {
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "1DEF456UVW789",
    "Invoices__GoogleApi__OAuth__ClientId": "123.apps.googleusercontent.com",
    "Invoices__GoogleApi__OAuth__ClientSecret": "GOCSPX-...",
    "Invoices__GoogleApi__OAuth__RefreshToken": "1//09..."
  }
}
```

**Using Service Account (Production):**
```json
{
  "Values": {
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "1DEF456UVW789",
    "Invoices__GoogleApi__ServiceAccountJson__KeyJson": "{\"type\":\"service_account\",\"project_id\":\"...\"}"
  }
}
```

**Using Service Account File (Development):**
```json
{
  "Values": {
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "1DEF456UVW789",
    "Invoices__GoogleApi__ServiceAccountFile__KeyPath": "path/to/service-account-key.json"
  }
}
```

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