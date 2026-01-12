namespace WaAccount.Investments.Import.Degiro;

public class DegiroImportConfig
{
    public string PurchasePrefix { get; set; } = "Kupno";
    public string SalePrefix { get; set; } = "Sprzeda¿";
    public string DividendPrefix { get; set; } = "Dywidenda";
    public string Culture { get; set; } = "pl-pl";
    public string FeePrefix { get; set; } = "DEGIRO ";
}
