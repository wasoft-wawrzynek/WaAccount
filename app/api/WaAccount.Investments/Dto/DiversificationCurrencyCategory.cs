namespace WaAccount.Investments.Dto;

public class DiversificationCurrencyCategory
{
    public string CurrencyCode { get; set; } = string.Empty;

    public DiversificationCategoryBreakdown Breakdown { get; set; } = new();
}
