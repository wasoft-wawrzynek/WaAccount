namespace WaAccount.Invoices.Configuration;

public class DefaultInvoiceSettings
{
    public required string RecipientEmail { get; set; }
    public required string RecipientName { get; set; }
    public required string PurchaseNumber { get; set; }
}
