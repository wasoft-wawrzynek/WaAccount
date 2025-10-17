using Google.Apis.Drive.v3;

namespace WaAccount.Invoices.Services.Storage;

public interface IDriveServiceFactory
{
    DriveService CreateDriveService();
}