namespace WaAccount.Invoices.Configuration;

public class BuyerDetails
{
    public string Name { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string AddressLine2 { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string CompanyNumber { get; set; } = string.Empty;
}
