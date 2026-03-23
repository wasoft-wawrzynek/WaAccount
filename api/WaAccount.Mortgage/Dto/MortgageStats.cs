namespace WaAccount.Mortgage.Dto;

public class MortgageStats
{
    public MortgageStatsAsOfToday AsOfToday { get; set; } = new();
    public MortgageStatsForecast Forecast { get; set; } = new();
    public MortgageStatsProgress Progress { get; set; } = new();
    public MortgageStatsOverpayments Overpayments { get; set; } = new();
}

public class MortgageStatsAsOfToday
{
    public decimal TotalCost { get; set; }
    public decimal CurrentBalance { get; set; }
    public decimal TotalInterestPaid { get; set; }
}

public class MortgageStatsForecast
{
    public decimal TotalPredictedCost { get; set; }
    public decimal TotalInstallmentsCost { get; set; }
    public decimal TotalOverpaymentsCost { get; set; }
    public decimal TotalInterest { get; set; }
}

public class MortgageStatsProgress
{
    public int InstallmentsPaidCount { get; set; }
    public int InstallmentsTotalCount { get; set; }
    public decimal InstallmentsPaidPercentage { get; set; }
    public decimal PrincipalPaid { get; set; }
    public decimal TotalPlannedPrincipal { get; set; }
    public decimal PrincipalPaidPercentage { get; set; }
}

public class MortgageStatsOverpayments
{
    public decimal TotalAmount { get; set; }
    public decimal InterestPart { get; set; }
    public decimal PrincipalPart { get; set; }
}
