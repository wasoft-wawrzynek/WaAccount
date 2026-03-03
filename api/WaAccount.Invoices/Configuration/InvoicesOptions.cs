namespace WaAccount.Invoices.Configuration;

public class InvoicesOptions
{
    public const string SectionName = "Invoices";

    public required SendGridSettings SendGrid { get; set; }
    public required string RecipientEmail { get; set; }
    public required string RecipientName { get; set; }
    public required string PurchaseNumber { get; set; }
    public required string BaseFolderId { get; set; }
    public required string SpreadsheetId { get; set; }
}
