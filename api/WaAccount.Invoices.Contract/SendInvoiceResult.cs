namespace WaAccount.Invoices.Contract;

public class SendInvoiceResult
{
    private SendInvoiceResult(bool success, string? errorMessage, string? recipientEmail, string? invoiceNumber)
    {
        Success = success;
        ErrorMessage = errorMessage;
        RecipientEmail = recipientEmail;
        InvoiceNumber = invoiceNumber;
    }

    public bool Success { get; }
    public string? ErrorMessage { get; set; }
    public string? RecipientEmail { get; set; }
    public string? InvoiceNumber { get; set; }

    public static SendInvoiceResult CreateSuccess(string recipientEmail, string invoiceNumber) => new(true, null, recipientEmail, invoiceNumber);

    public static SendInvoiceResult CreateFailure(string errorMessage, string? recipientEmail = null, string? invoiceNumber = null) => new(false, errorMessage, recipientEmail, invoiceNumber);
}