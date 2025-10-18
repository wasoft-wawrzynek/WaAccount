# Google Drive OAuth 2.0 Setup Guide

This guide will help you set up OAuth 2.0 authentication for Google Drive integration in your WaAccount application.

## Step 1: Create Google Cloud Project and Enable Drive API

1. Go to the [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select an existing one
3. Enable the Google Drive API:
   - Go to **APIs & Services** > **Library**
   - Search for "Google Drive API"
   - Click on it and press **Enable**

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
   - Find and select: `https://www.googleapis.com/auth/drive.file`
   - Click **UPDATE** then **SAVE**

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
                new[] { DriveService.Scope.DriveFile },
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

Update your `local.settings.json` with the OAuth settings:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Invoices__GoogleDrive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleDrive__OAuth__ClientId": "your-client-id.googleusercontent.com",
    "Invoices__GoogleDrive__OAuth__ClientSecret": "your-client-secret",
    "Invoices__GoogleDrive__OAuth__RefreshToken": "your-refresh-token"
  }
}
```

### Alternative Authentication Methods

If you prefer to use service account authentication instead, you can use one of these configurations:

**Service Account JSON (for production):**
```json
{
  "Values": {
    "Invoices__GoogleDrive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleDrive__ServiceAccountJson__KeyJson": "{\"type\":\"service_account\",\"project_id\":\"...\"}"
  }
}
```

**Service Account File (for development):**
```json
{
  "Values": {
    "Invoices__GoogleDrive__BaseFolderId": "your-folder-id",
    "Invoices__GoogleDrive__ApplicationName": "WaAccount Invoices",
    "Invoices__GoogleDrive__ServiceAccountFile__KeyPath": "path/to/your/service-account-key.json"
  }
}
```

## Step 7: Test the Integration

Run your Azure Functions application and test the invoice generation. The files should now upload to your personal Google Drive folder without any permission issues!

## Security Notes

- **Never commit** your `local.settings.json` with real credentials to source control
- For production deployment, use Azure App Settings or Key Vault to store these sensitive values
- The refresh token allows long-term access to your Google Drive, so keep it secure
- Consider creating a dedicated Google account for this application if you prefer separation

## Troubleshooting

- If you get "invalid_grant" errors, your refresh token may have expired. Re-run the authorization process.
- If you get scope errors, make sure you've added the correct scopes during OAuth consent screen setup.
- If uploads fail, verify the folder ID is correct and the folder exists in your Drive.