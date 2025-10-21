namespace WaAccount.Invoices.Services;

public class SendInvoiceResult
{
    private SendInvoiceResult(bool success, string? errorMessage, string? driveFileUrl)
    {
        Success = success;
        ErrorMessage = errorMessage;
        DriveFileUrl = driveFileUrl;
    }

    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? DriveFileUrl { get; init; }

    public static SendInvoiceResult CreateSuccess(string driveFileUrl) => new(true, null, driveFileUrl);

    public static SendInvoiceResult CreateFailure(string errorMessage) => new(false, errorMessage, null);
}