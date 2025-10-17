namespace WaAccount.Invoices.Contract;

public class SendInvoiceRequest
{
    public required InvoiceData InvoiceData { get; set; } = null!;
    public required string RecipientEmail { get; set; }
    public required string RecipientName { get; set; }
}
