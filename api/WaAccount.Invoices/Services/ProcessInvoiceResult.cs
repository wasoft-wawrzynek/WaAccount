namespace WaAccount.Invoices.Services;

public class ProcessInvoiceResult
{
    private ProcessInvoiceResult(bool success, string? errorMessage, string? driveFileUrl)
    {
        Success = success;
        ErrorMessage = errorMessage;
        DriveFileUrl = driveFileUrl;
    }

    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? DriveFileUrl { get; init; }

    public static ProcessInvoiceResult CreateSuccess(string driveFileUrl) => new(true, null, driveFileUrl);

    public static ProcessInvoiceResult CreateFailure(string errorMessage) => new(false, errorMessage, null);
}