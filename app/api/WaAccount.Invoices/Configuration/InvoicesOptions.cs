namespace WaAccount.Invoices.Configuration;

public class InvoicesOptions
{
    public const string SectionName = "Invoices";

    public required ResendSettings Resend { get; set; }
    public required string RecipientEmail { get; set; }
    public required string RecipientName { get; set; }
    public required string PurchaseNumber { get; set; }
    public required string BaseFolderId { get; set; }
    public required string SpreadsheetId { get; set; }
    public SellerDetails Seller { get; set; } = new();
    public BuyerDetails Buyer { get; set; } = new();
    public string ContractDate { get; set; } = string.Empty;
}
