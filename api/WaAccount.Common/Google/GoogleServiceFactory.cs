using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WaAccount.Common.Google;

public interface IGoogleServiceFactory
{
    /// <summary>
    /// Creates an authenticated Google Drive client with full Drive scope.
    /// </summary>
    DriveService CreateDriveService();

    /// <summary>
    /// Creates an authenticated Google Sheets client with read-write scope.
    /// </summary>
    SheetsService CreateSheetsService();
}

public class GoogleServiceFactory(ILogger<GoogleServiceFactory> logger, IOptions<GoogleApiOptions> options, IGoogleCredentialFactory credentialFactory) : IGoogleServiceFactory
{
    public DriveService CreateDriveService()
    {
        try
        {
            var credential = credentialFactory.CreateCredential(DriveService.Scope.Drive);
            return new DriveService(new BaseClientService.Initializer { HttpClientInitializer = credential, ApplicationName = options.Value.ApplicationName });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize Google Drive service authentication");
            throw;
        }
    }

    public SheetsService CreateSheetsService()
    {
        try
        {
            var credential = credentialFactory.CreateCredential(SheetsService.Scope.Spreadsheets);
            return new SheetsService(new BaseClientService.Initializer { HttpClientInitializer = credential, ApplicationName = options.Value.ApplicationName });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize Google Sheets service authentication");
            throw;
        }
    }
}
