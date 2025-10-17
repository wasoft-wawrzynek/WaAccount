# Google Drive Configuration Guide

The WaAccount application supports three different Google Drive authentication methods. The configuration is part of the unified `InvoicesOptions` class, maintaining logical hierarchy while keeping authentication methods cleanly separated.

## Configuration Structure

All Google Drive settings are under the `Invoices:GoogleDrive` section (part of the main `Invoices` configuration) with three optional subsections for different authentication methods:

```json
{
  "Invoices": {
    "GoogleDrive": {
      "BaseFolderId": "your-google-drive-folder-id",
      "ApplicationName": "WaAccount Invoices",
      
      // Option 1: OAuth 2.0 User Authentication (recommended for personal accounts)
      "OAuth": {
        "ClientId": "your-client-id.googleusercontent.com",
        "ClientSecret": "your-client-secret",
        "RefreshToken": "your-refresh-token"
      },
      
      // Option 2: Service Account with JSON key (for production)
      "ServiceAccountJson": {
        "KeyJson": "{\"type\":\"service_account\",\"project_id\":\"...\"}"
      },
      
      // Option 3: Service Account with file path (for development)
      "ServiceAccountFile": {
        "KeyPath": "path/to/service-account-key.json"
      }
    }
  }
}
```

## Authentication Priority

The application will choose the authentication method in this order:
1. **OAuth 2.0** - if OAuth section has all required fields filled
2. **Service Account JSON** - if ServiceAccountJson section has KeyJson filled
3. **Service Account File** - if ServiceAccountFile section has KeyPath filled

**Important**: Only configure ONE authentication method. The others should be omitted or left empty.

## Configuration Examples

### 1. OAuth 2.0 Configuration (local.settings.json)

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Invoices__SendGrid__ApiKey": "your-sendgrid-api-key",
    "Invoices__SendGrid__TemplateId": "your-template-id",
    "Invoices__SendGrid__FromEmail": "your-email@example.com",
    "Invoices__SendGrid__FromName": "Your Name",
    "Invoices__GoogleDrive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleDrive__OAuth__ClientId": "123456789.apps.googleusercontent.com",
    "Invoices__GoogleDrive__OAuth__ClientSecret": "GOCSPX-abcdefghijklmnop",
    "Invoices__GoogleDrive__OAuth__RefreshToken": "1//0ABC123XYZ789"
  }
}
```

### 2. Service Account JSON Configuration (production)

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Invoices__SendGrid__ApiKey": "your-sendgrid-api-key",
    "Invoices__SendGrid__TemplateId": "your-template-id",
    "Invoices__SendGrid__FromEmail": "your-email@example.com",
    "Invoices__SendGrid__FromName": "Your Name",
    "Invoices__GoogleDrive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleDrive__ServiceAccountJson__KeyJson": "{\"type\":\"service_account\",\"project_id\":\"your-project\",\"private_key_id\":\"...\",\"private_key\":\"...\",\"client_email\":\"...\",\"client_id\":\"...\",\"auth_uri\":\"...\",\"token_uri\":\"...\",\"auth_provider_x509_cert_url\":\"...\",\"client_x509_cert_url\":\"...\"}"
  }
}
```

### 3. Service Account File Configuration (development)

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Invoices__SendGrid__ApiKey": "your-sendgrid-api-key",
    "Invoices__SendGrid__TemplateId": "your-template-id",
    "Invoices__SendGrid__FromEmail": "your-email@example.com",
    "Invoices__SendGrid__FromName": "Your Name",
    "Invoices__GoogleDrive__BaseFolderId": "1ABC123XYZ789",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleDrive__ServiceAccountFile__KeyPath": "C:\\path\\to\\service-account-key.json"
  }
}
```

## When to Use Each Method

### OAuth 2.0 (Recommended for Personal Use)
- ✅ Works with personal Google accounts
- ✅ No storage quota issues
- ✅ Easy to set up for individual developers
- ❌ Requires browser-based authorization flow initially

### Service Account JSON (Production/CI/CD)
- ✅ No user interaction required
- ✅ Works well in automated environments
- ✅ Can be stored securely in environment variables
- ❌ Requires Google Workspace or Shared Drives for file storage
- ❌ More complex setup

### Service Account File (Development)
- ✅ Easy to manage during development
- ✅ No need to escape JSON in configuration
- ❌ File must be present on the server
- ❌ Requires Google Workspace or Shared Drives for file storage

## Setup Guides

- For OAuth 2.0 setup: See `GoogleDriveOAuthSetup.md`
- For Service Account setup: Create service account in Google Cloud Console, download JSON key
- For Shared Drives setup: Required for service accounts to avoid storage quota issues

## Troubleshooting

### Error: "No valid Google Drive authentication configured"
- Make sure at least one authentication section is properly configured
- Check that all required fields in the chosen method are filled

### OAuth Errors: "invalid_grant"
- Refresh token may have expired - re-run authorization flow
- Check that client ID and secret are correct

### Service Account Errors: "Service Accounts do not have storage quota"
- Service accounts require Shared Drives or Google Workspace
- Cannot upload to personal Google Drive folders

### File Not Found Errors (Service Account File)
- Check that the file path exists and is accessible
- Use absolute paths in production environments