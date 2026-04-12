namespace WaAccount.Degiro.Dto;

public class PreviousYearLoss
{
    public int Year { get; set; }
    public decimal LossAmountPln { get; set; }
}

public class PitYearSummary
{
    public int Year { get; set; }
    public decimal SalesRevenuePln { get; set; }
    public decimal SalesCostPln { get; set; }
    public decimal TransactionFeesPln { get; set; }
    public decimal DividendsTotalPln { get; set; }
    public decimal TaxDeductibleCostsPln { get; set; }
    public decimal DividendTaxPln { get; set; }
    public IReadOnlyList<PreviousYearLoss> PreviousYearLosses { get; set; } = [];
}
