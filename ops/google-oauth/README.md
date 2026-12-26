# Google OAuth setup

One-off console tool that produces the OAuth 2.0 refresh token the API uses for Google Drive and Google Sheets. Both Invoices (PDF upload, time-log sheet) and Degiro (yearly tax export to a sheet) share one set of credentials. The API supports OAuth only; service accounts cannot reach a personal "My Drive" and are not implemented.

## 1. Google Cloud project and APIs
1. In the [Google Cloud Console](https://console.cloud.google.com/) create or select a project.
2. **APIs & Services > Library**: enable **Google Drive API** and **Google Sheets API**.

## 2. OAuth consent screen (before creating credentials)
1. **APIs & Services > OAuth consent screen**; first time: user type **External**.
2. **Branding**: app name, support email, developer contact.
3. **Audience > Test users**: add the Google account that owns the Drive folders.
4. **Data access > Add or remove scopes**: add `https://www.googleapis.com/auth/drive` and `https://www.googleapis.com/auth/spreadsheets`.

> Use the full `drive` scope, not `drive.file`. `drive.file` only sees files the app created itself, so manually created folders are invisible.

## 3. OAuth client ID
1. **APIs & Services > Credentials > Create credentials > OAuth client ID**, type **Desktop application**.
2. Download the JSON file.

## 4. Get the refresh token
1. Save the JSON as `ops/google-oauth/secret/client_secret.json` (`secret/` is git-ignored).
2. From `ops/google-oauth/` run `dotnet run`. A browser opens; sign in with the test user and grant access.
3. The console prints the client ID, client secret and refresh token.

The tool caches the token in `output/` (git-ignored). Delete `output/` before running it again, otherwise no browser opens and the old token is reused.

## 5. Configure the app
Both hosts register Invoices and Degiro, so both need the keys: `app/api/WaAccount.Api/local.settings.json` and `app/api/WaAccount.Schedules/local.settings.json` (templates: `local.settings.example.json` next to each; the real files are git-ignored). Deployed Function Apps use the same keys as app settings.

| Key | Used by | Value |
|---|---|---|
| `GoogleApi__ClientId` | Invoices, Degiro | client ID from step 4 |
| `GoogleApi__ClientSecret` | Invoices, Degiro | client secret from step 4 |
| `GoogleApi__RefreshToken` | Invoices, Degiro | refresh token from step 4 |
| `GoogleApi__ApplicationName` | Invoices, Degiro | any name, e.g. `WaAccount` |
| `Invoices__BaseFolderId` | Invoices | Drive folder ID for invoice PDFs (the part after `/folders/` in its URL) |
| `Invoices__SpreadsheetId` | Invoices | ID of the time-log sheet |
| `Degiro__BaseFolderId` | Degiro | Drive folder ID for the yearly export |

## Troubleshooting
- **"Invalid grant" / token expired:** delete `output/`, rerun step 4, update the refresh token.
- **"Insufficient permissions" / "File not found" / manually created folders not visible:** the token was issued for `drive.file`. Fix the scope (step 2), then regenerate the token.
- **Changing scopes:** update them on the consent screen, revoke the old grant at <https://myaccount.google.com/permissions>, delete `output/`, rerun step 4. Existing refresh tokens never gain new scopes.
- **Uploads fail:** check the folder ID and that the folder belongs to the account that granted access.

Treat all three values like passwords: never commit them; rotate by revoking the grant and repeating step 4.
