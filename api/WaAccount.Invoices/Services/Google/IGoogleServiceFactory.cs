using Google.Apis.Drive.v3;
using Google.Apis.Sheets.v4;

namespace WaAccount.Invoices.Services.Google;

public interface IGoogleServiceFactory
{
    DriveService CreateDriveService();
    SheetsService CreateSheetsService();
}
