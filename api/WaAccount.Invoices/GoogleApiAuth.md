# Google API Authentication Setup Guide

This guide explains how to set up authentication for Google Drive and Google Sheets integration in your WaAccount application.

## Authentication Methods Overview

There are two main authentication methods available:

1. **Service Account (Recommended)** - Best for server-to-server integration
2. **OAuth 2.0** - Required for personal Google Drive accounts

## Method 1: Service Account Authentication (Recommended)

### Why Use Service Account?

Service accounts are ideal for server applications because:
- No user interaction required
- Credentials don't expire (no refresh token management)
- Better for automated processes
- More secure for production environments

### Important Limitations

⚠️ **Service accounts CANNOT access personal Google Drive accounts directly!**

Service accounts work with:
- ✅ Google Workspace accounts (G Suite)
- ✅ Folders/files explicitly shared with the service account email
- ✅ Files created by the service account itself

Service accounts DO NOT work with:
- ❌ Personal Gmail Drive folders that you own (unless explicitly shared)
- ❌ "My Drive" in personal accounts without sharing

### Step 1: Create Google Cloud Project and Enable APIs

1. Go to the [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select an existing one
3. Enable the required APIs:
   - Go to **APIs & Services** > **Library**
   - Search for "Google Drive API" and click **Enable**
   - Search for "Google Sheets API" and click **Enable**

### Step 2: Create Service Account

1. Go to **APIs & Services** > **Credentials**
2. Click **+ CREATE CREDENTIALS** > **Service Account**
3. Fill in the details:
   - Service account name: "WaAccount Invoices Service"
   - Service account ID: (auto-generated, e.g., `waaccount-invoices`)
   - Description: "Service account for invoice generation"
4. Click **CREATE AND CONTINUE**
5. Skip the optional steps (Grant access & Grant users access)
6. Click **DONE**

### Step 3: Create and Download Service Account Key

1. In the **Credentials** page, find your newly created service account
2. Click on the service account email to open its details
3. Go to the **Keys** tab
4. Click **ADD KEY** > **Create new key**
5. Choose **JSON** format
6. Click **CREATE**
7. The JSON key file will be downloaded automatically
8. **Important**: Save this file securely - it contains sensitive credentials!

### Step 4: Share Google Drive Folder with Service Account

Since service accounts cannot access your personal Drive directly, you need to share the target folder:

1. Open [Google Drive](https://drive.google.com)
2. Navigate to the folder where invoices should be stored
3. Right-click the folder and select **Share**
4. In the "Share with people and groups" field, enter the service account email
   - Format: `waaccount-invoices@your-project-id.iam.gserviceaccount.com`
   - You can find this email in the service account details in Google Cloud Console
5. Set permission to **Editor** (allows creating/modifying files)
6. Uncheck "Notify people" (service accounts don't need notifications)
7. Click **Share**
8. Copy the **Folder ID** from the URL (the long string after `/folders/` in the URL)

### Step 5: Configure Application Settings

Update your `local.settings.json` with service account settings:

```json
{
  "IsEncrypted": false,
  "Values": {
    "Invoices__GoogleApi__AuthenticationType": "ServiceAccount",
    "Invoices__GoogleApi__ServiceAccount__JsonKeyPath": "e:\\Projects\\GitHub\\WaAccount\\api\\WaAccount.Invoices\\secrets\\service-account-key.json",
    "Invoices__GoogleDrive__BaseFolderId": "your-folder-id-from-drive-url",
    "Invoices__GoogleSheet__SpreadsheetId": "your-spreadsheet-id"
  }
}
```

**Notes:**
- Copy the downloaded JSON key file to the path specified in `JsonKeyPath`
- Use absolute path or relative path from the application root
- The same service account is used for both Google Drive and Google Sheets

### Step 6: Share Google Sheet with Service Account (if applicable)

If you're using Google Sheets for logging:

1. Open your Google Sheet
2. Click **Share** button
3. Enter the service account email
4. Set permission to **Editor**
5. Click **Share**

## Method 2: OAuth 2.0 Authentication

OAuth 2.0 is required if you need to access personal Google Drive accounts ("My Drive" folders).

### When to Use OAuth 2.0

Use OAuth when:
- Working with personal Gmail accounts
- Need to access user's "My Drive" directly
- Cannot share folders with service account
- Testing locally with your personal account

### Important: OAuth Setup is More Complex

OAuth requires:
- ✅ One-time authorization flow to get refresh token
- ✅ Refresh token management (tokens can expire)
- ✅ OAuth consent screen configuration
- ✅ User must authorize the application

For detailed OAuth 2.0 setup instructions, refer to:
- **[GoogleApiAuth Console Application](../../../tools/google/GoogleApiAuth/readme.md)** - Step-by-step guide with helper tool
- Helper tool generates refresh token automatically
- Includes troubleshooting for common OAuth issues

### Quick OAuth Configuration Reference

Once you have OAuth credentials, configure your `local.settings.json`:

```json
{
  "IsEncrypted": false,
  "Values": {
    "Invoices__GoogleApi__AuthenticationType": "OAuth",
    "Invoices__GoogleApi__OAuth__ClientId": "your-client-id.googleusercontent.com",
    "Invoices__GoogleApi__OAuth__ClientSecret": "your-client-secret",
    "Invoices__GoogleApi__OAuth__RefreshToken": "your-refresh-token",
    "Invoices__GoogleDrive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleSheet__SpreadsheetId": "your-spreadsheet-id"
  }
}
```

## Choosing the Right Authentication Method

| Criteria | Service Account | OAuth 2.0 |
|----------|----------------|-----------|
| **Server automation** | ✅ Excellent | ⚠️ Possible but complex |
| **Personal Drive access** | ❌ No (must share) | ✅ Yes |
| **Workspace/G Suite** | ✅ Yes | ✅ Yes |
| **Setup complexity** | ⭐⭐ Simple | ⭐⭐⭐⭐ Complex |
| **Token management** | ✅ No expiration | ⚠️ Refresh token expires |
| **Production ready** | ✅ Recommended | ⚠️ Not ideal |

**Recommendation**: Use Service Account for production deployments. Use OAuth only if you absolutely need personal Drive access and cannot share folders.

## Troubleshooting

### Service Account: "File Not Found" or "Insufficient Permissions"
- Verify the folder/file is shared with the service account email
- Check that the service account has **Editor** permission (not Viewer)
- Confirm the BaseFolderId is correct
- Service accounts cannot access unshared personal Drive files

### Service Account: "Invalid Credentials"
- Ensure the JSON key file path is correct
- Verify the JSON file is valid (not corrupted)
- Check that the service account still exists in Google Cloud Console
- Make sure the APIs (Drive, Sheets) are enabled

### OAuth: Token Issues
- See the [GoogleApiAuth documentation](../../../tools/google/GoogleApiAuth/readme.md) for OAuth-specific troubleshooting

## Security Best Practices

1. **Never commit credentials to source control**
   - Add `local.settings.*.json` to `.gitignore`
   - Add `secrets/` folder to `.gitignore`
   - Use environment variables in production

2. **Restrict service account permissions**
   - Only share necessary folders
   - Use principle of least privilege
   - Regularly audit service account access

3. **Rotate credentials periodically**
   - Delete old service account keys
   - Generate new keys annually
   - Update application configuration

4. **Monitor API usage**
   - Check Google Cloud Console for unusual activity
   - Set up billing alerts
   - Review API quotas and limits
