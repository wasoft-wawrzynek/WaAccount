namespace WaAccount.Invoices.Dto;

public class HolidayFundCalculationResult
{
    public decimal BaselineGrossIncome { get; set; }
    public decimal CurrentGrossIncome { get; set; }
    public double GrossIncomePercentage { get; set; }

    public decimal EstimatedBaselineNetIncome { get; set; }
    public decimal EstimatedCurrentNetIncome { get; set; }
    
    public decimal EstimatedFundActionAmount { get; set; }
    public double FundActionPercentage { get; set; }
}
