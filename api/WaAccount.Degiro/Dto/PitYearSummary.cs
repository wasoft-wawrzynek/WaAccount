namespace WaAccount.Degiro.Dto;

public class PreviousYearLoss
{
    public int Year { get; set; }
    public decimal LossAmountPln { get; set; }
    public decimal AlreadySettledPln { get; set; }
    public decimal SettledThisYearPln { get; set; }
}

public class PitCapitalGainsSummary
{
    public decimal SalesRevenuePln { get; set; }
    public decimal SalesCostPln { get; set; }
    public decimal TransactionFeesPln { get; set; }
    public decimal TaxDeductibleCostsPln { get; set; }
    public IReadOnlyList<PreviousYearLoss> PreviousYearLosses { get; set; } = [];
    public decimal TotalLossToDeductPln { get; set; }
}

public class PitDividendsSummary
{
    public decimal DividendsTotalPln { get; set; }
    public decimal DividendTaxPln { get; set; }
}

public class PitYearSummary
{
    public int Year { get; set; }
    public PitCapitalGainsSummary CapitalGains { get; set; } = new();
    public PitDividendsSummary Dividends { get; set; } = new();
}
