# Google API OAuth 2.0 Setup Guide

This guide will help you set up OAuth 2.0 authentication for Google Drive and Google Sheets integration in your WaAccount application. The unified configuration allows you to use the same credentials for both services.

## Step 1: Create Google Cloud Project and Enable APIs

1. Go to the [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select an existing one
3. Enable the required APIs:
   - Go to **APIs & Services** > **Library**
   - Search for "Google Drive API" and click **Enable**
   - Search for "Google Sheets API" and click **Enable**

## Step 2: Configure OAuth Consent Screen

**Important**: You must configure the OAuth Consent Screen BEFORE creating OAuth credentials!

1. Go to **APIs & Services** > **OAuth consent screen** (NOT Credentials!)
2. If this is your first time, choose **External** user type and click **CREATE**
3. Go to the **Branding** tab:
   - App name: "WaAccount Invoices"
   - User support email: Your email
   - Developer contact information: Your email
   - Click **SAVE**
4. Go to the **Audience** tab:
   - In the **Test users** section, click **+ ADD USERS**
   - **CRITICAL**: Add your email address (the one you'll use to log in)
   - Click **ADD** then **SAVE**
5. Go to the **Data access** tab:
   - Click **ADD OR REMOVE SCOPES**
   - Search for "Google Drive API"
   - **IMPORTANT**: Find and select `https://www.googleapis.com/auth/drive` (NOT `drive.file`)
   - This gives full access to all your Google Drive files and folders
   - Click **UPDATE** then **SAVE**

> **?? Critical Scope Information:**
> - `https://www.googleapis.com/auth/drive.file` - Only accesses files created by the app (LIMITED)
> - `https://www.googleapis.com/auth/drive` - Full access to all Drive files and folders (REQUIRED)
> 
> You MUST use the full `drive` scope to access manually-created folders. The `drive.file` scope will only let the app see folders it created itself.

## Step 3: Create OAuth 2.0 Client ID

Now that the consent screen is configured, create the OAuth credentials:

1. Go to **APIs & Services** > **Credentials**
2. Click **+ CREATE CREDENTIALS** > **OAuth client ID**
3. For Application type, choose **Desktop application**
4. Give it a name like "WaAccount Desktop Client"
5. Click **Create**
6. **Important**: Download the JSON file and save it securely

## Step 4: Get Refresh Token

You'll need to run a one-time authorization to get a refresh token. Create this simple console application:

### Create a temporary console app:

```bash
mkdir GoogleDriveAuth
cd GoogleDriveAuth
dotnet new console
dotnet add package Google.Apis.Drive.v3
dotnet add package Google.Apis.Auth
```

### Replace Program.cs with:

```csharp
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Util.Store;
using System.Threading;

class Program
{
    static async Task Main(string[] args)
    {
        // Path to your downloaded OAuth credentials JSON file
        string credentialsPath = "path/to/your/credentials.json";
        
        GoogleClientSecrets clientSecrets;
        using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
        {
            clientSecrets = GoogleClientSecrets.FromStream(stream);
        }

        UserCredential credential;
        using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
        {
            string credPath = "token.json";
            credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                GoogleClientSecrets.FromStream(stream).Secrets,
                [DriveService.Scope.Drive, DriveService.Scope.DriveFile, SheetsService.Scope.Spreadsheets],
                "user",
                CancellationToken.None,
                new FileDataStore(credPath, true));
        }

        Console.WriteLine("=== Google Drive OAuth Credentials ===");
        Console.WriteLine($"Client ID: {clientSecrets.Secrets.ClientId}");
        Console.WriteLine($"Client Secret: {clientSecrets.Secrets.ClientSecret}");
        Console.WriteLine($"Refresh Token: {credential.Token.RefreshToken}");
        Console.WriteLine("\nSave these values in your configuration!");
        Console.ReadLine();
    }
}
```

> **?? Important Note:**
> - If you run this app multiple times, delete the `token.json` folder first
> - The app caches tokens locally, so it won't request new permissions if the cache exists
> - The first time you run it, a browser window will open for authorization

### Run the application:

```bash
dotnet run
```

This will:
1. Open a browser window
2. Ask you to sign in to Google
3. Request permission to access your Google Drive
4. Display the refresh token, client ID, and client secret

**Important**: Save these three values securely!

## Step 5: Get Your Root Folder ID

1. Go to [Google Drive](https://drive.google.com)
2. Create a folder for your invoices (e.g., "WaAccount Invoices")
3. Right-click the folder and select **Get link**
4. The URL will look like: `https://drive.google.com/drive/folders/1ABC...XYZ`
5. The folder ID is the part after `/folders/`: `1ABC...XYZ`

## Step 6: Update Your Configuration

Update your `local.settings.json` with the unified Google API settings:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "your-spreadsheet-id",
    "Invoices__GoogleApi__OAuth__ClientId": "your-client-id.googleusercontent.com",
    "Invoices__GoogleApi__OAuth__ClientSecret": "your-client-secret",
    "Invoices__GoogleApi__OAuth__RefreshToken": "your-refresh-token",
    "Invoices__Default__PurchaseNumber": "6430 0000 0507",
    "Invoices__Default__RecipientEmail": "recipient@example.com",
    "Invoices__Default__RecipientName": "Recipient Name"
  }
}
```

**Note**: The same OAuth credentials are used for both Google Drive and Google Sheets access.

### Alternative Authentication Methods

If you prefer to use service account authentication instead, you can use one of these configurations:

**Service Account JSON (for production):**
```json
{
  "Values": {
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "your-spreadsheet-id",
    "Invoices__GoogleApi__ServiceAccountJson__KeyJson": "{\"type\":\"service_account\",\"project_id\":\"...\"}"
  }
}
```

**Service Account File (for development):**
```json
{
  "Values": {
    "Invoices__GoogleApi__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleApi__Drive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleApi__Sheet__SpreadsheetId": "your-spreadsheet-id",
    "Invoices__GoogleApi__ServiceAccountFile__KeyPath": "path/to/your/service-account-key.json"
  }
}
```

## Step 7: Test the Integration

Run your Azure Functions application and test the invoice generation. The files should now upload to your personal Google Drive folder and read data from Google Sheets without any permission issues!

## Security Notes

- **Never commit** your `local.settings.json` with real credentials to source control
- For production deployment, use Azure App Settings or Key Vault to store these sensitive values
- The refresh token allows long-term access to your Google Drive and Sheets, so keep it secure
- Consider creating a dedicated Google account for this application if you prefer separation
- The same OAuth credentials grant access to both Drive and Sheets, simplifying credential management

## Troubleshooting

### "Invalid Grant" or "Token Expired" Errors
- Your refresh token may have expired - re-run the authorization process
- Delete the old token cache (`token.json` folder) before generating a new refresh token

### "Insufficient Permissions" or "File Not Found" Errors
- **Most common cause**: You're using the wrong OAuth scope
- Check that you configured `https://www.googleapis.com/auth/drive` (not `drive.file`)
- If you changed the scope, you MUST regenerate the refresh token
- Old refresh tokens don't automatically get new permissions

### Cannot Access Manually-Created Folders
- This happens when using `drive.file` scope instead of `drive` scope
- The `drive.file` scope only allows access to files/folders created by the app
- Solution: Use `drive` scope and regenerate your refresh token

### Browser Doesn't Open When Running Authorization App
- The app is using a cached token from `token.json`
- Delete the `token.json` folder and run the app again
- The browser should now open for fresh authorization

### Uploads Fail or Folders Not Created
- Verify the BaseFolderId is correct
- Check that the folder exists in your Google Drive
- Ensure the refresh token has the correct scope (`drive`)

### Changing OAuth Scopes
If you need to change OAuth scopes after initial setup:
1. Go to Google Cloud Console > OAuth consent screen > Data access
2. Update the scopes
3. **Critical**: Delete old authorization in Google account settings (https://myaccount.google.com/permissions)
4. Delete the `token.json` cache folder
5. Re-run the authorization console app with updated scope
6. Copy the NEW refresh token to your configuration

> **Remember**: Changing scopes in the OAuth consent screen doesn't update existing tokens. You must regenerate the refresh token!