namespace WaAccount.Invoices.Dto;

public class HolidayFundCalculationResult
{
    public decimal BaselineGrossIncome { get; set; }
    public decimal CurrentGrossIncome { get; set; }
    public double GrossIncomePercentage { get; set; }
    public decimal FundActionAmount { get; set; }
}
