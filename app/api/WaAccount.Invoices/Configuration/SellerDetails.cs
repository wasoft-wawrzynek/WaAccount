namespace WaAccount.Invoices.Configuration;

public class SellerDetails
{
    public string Name { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string BankAccount { get; set; } = string.Empty;
    public string Signatory { get; set; } = string.Empty;
}
