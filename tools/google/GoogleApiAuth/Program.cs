using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Sheets.v4;
using Google.Apis.Util.Store;

class Program
{
    static async Task Main(string[] args)
    {
        // Path to your downloaded OAuth credentials JSON file
        string credentialsPath = "./secret/client_secret.json";

        GoogleClientSecrets clientSecrets;
        using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
        {
            clientSecrets = GoogleClientSecrets.FromStream(stream);
        }

        UserCredential credential;
        using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
        {
            string credPath = "output";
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
