namespace WaAccount.Invoices.Contract;

public class SendInvoiceResult
{
    private SendInvoiceResult(
        bool success, 
        string? errorMessage, 
        string? recipientEmail, 
        string? invoiceNumber,
        string? driveFileUrl)
    {
        Success = success;
        ErrorMessage = errorMessage;
        RecipientEmail = recipientEmail;
        InvoiceNumber = invoiceNumber;
        DriveFileUrl = driveFileUrl;
    }

    public bool Success { get; }
    public string? ErrorMessage { get; set; }
    public string? RecipientEmail { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? DriveFileUrl { get; set; }

    public static SendInvoiceResult CreateSuccess(
        string recipientEmail, 
        string invoiceNumber,
        string driveFileUrl) => new(true, null, recipientEmail, invoiceNumber, driveFileUrl);

    public static SendInvoiceResult CreateFailure(
        string errorMessage, 
        string? recipientEmail = null, 
        string? invoiceNumber = null) => new(false, errorMessage, recipientEmail, invoiceNumber, null);
}