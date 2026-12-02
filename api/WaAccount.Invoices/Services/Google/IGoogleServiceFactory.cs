using Google.Apis.Drive.v3;
using Google.Apis.Sheets.v4;

namespace WaAccount.Invoices.Services.Google;

public interface IGoogleServiceFactory
{
    /// <summary>
    /// Creates an authenticated Google Drive client with full Drive scope.
    /// </summary>
    DriveService CreateDriveService();

    /// <summary>
    /// Creates an authenticated read-only Google Sheets client.
    /// </summary>
    SheetsService CreateSheetsService();
}
