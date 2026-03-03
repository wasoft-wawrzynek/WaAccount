namespace WaAccount.Degiro.Dto;

public class PitYearSummary
{
    public int Year { get; set; }
    public decimal SalesRevenuePln { get; set; }
    public decimal SalesCostPln { get; set; }
    public decimal TransactionFeesPln { get; set; }
    public decimal DividendsTotalPln { get; set; }
    public decimal TaxDeductibleCostsPln { get; set; }
    public decimal DividendTaxPln { get; set; }
}
