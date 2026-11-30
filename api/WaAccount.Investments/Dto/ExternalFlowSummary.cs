namespace WaAccount.Investments.Dto;

public class ExternalFlowSummary
{
    public decimal TotalDeposited { get; set; }

    public decimal TotalNetFlow { get; set; }

    public decimal TotalInLoans { get; set; }

    public decimal AverageYearlyDeposited { get; set; }

    public decimal AverageYearlyNetFlow { get; set; }

    public int YearsInAverage { get; set; }

    public List<ExternalFlowYearlyPoint> YearlyPoints { get; set; } = [];
}
