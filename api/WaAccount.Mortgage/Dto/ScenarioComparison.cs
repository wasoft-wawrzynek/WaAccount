namespace WaAccount.Mortgage.Dto;

public class ScenarioComparison
{
    public string MortgageName { get; set; } = null!;
    public string AltScenarioName { get; set; } = null!;
    public List<ComparisonRow> Rows { get; set; } = [];
    public List<ComparisonEvent> Events { get; set; } = [];
}

public class ComparisonRow
{
    public int InstallmentNumber { get; set; }
    public DateTime Date { get; set; }
    public decimal? MainInstallmentAmount { get; set; }
    public decimal MainTotalPaid { get; set; }
    public decimal MainRemainingPrincipal { get; set; }
    public decimal MainTotalCost { get; set; }
    public decimal? AltInstallmentAmount { get; set; }
    public decimal AltTotalPaid { get; set; }
    public decimal AltRemainingPrincipal { get; set; }
    public decimal AltTotalCost { get; set; }
    public decimal CostDifference { get; set; }
}

public class ComparisonEvent
{
    /// <summary>
    /// "overpayment" or "disbursement"
    /// </summary>
    public string Type { get; set; } = null!;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    /// <summary>
    /// "mainOnly", "altOnly", or "both"
    /// </summary>
    public string Scope { get; set; } = null!;
}
