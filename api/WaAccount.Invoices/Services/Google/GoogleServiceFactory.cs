using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;

namespace WaAccount.Invoices.Services.Google;

public class GoogleServiceFactory(ILogger<GoogleServiceFactory> logger, IOptions<InvoicesOptions> options, IGoogleCredentialFactory credentialFactory) : IGoogleServiceFactory
{
    public DriveService CreateDriveService()
    {
        try
        {
            var credential = credentialFactory.CreateCredential(DriveService.Scope.Drive);

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = options.Value.GoogleApi.ApplicationName,
            });

            return service;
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
            var credential = credentialFactory.CreateCredential(SheetsService.Scope.SpreadsheetsReadonly);

            var service = new SheetsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = options.Value.GoogleApi.ApplicationName,
            });

            return service;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize Google Sheets service authentication");
            throw;
        }
    }
}
