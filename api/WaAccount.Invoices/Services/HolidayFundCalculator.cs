using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Services;

public class HolidayFundCalculationResult
{
    public decimal ExpectedNetIncome { get; set; }
    public decimal ActualNetIncome { get; set; }
    public decimal FundActionAmount { get; set; }
}

public interface IHolidayFundCalculator
{
    HolidayFundCalculationResult Calculate(InvoiceData invoiceData);
}

public class HolidayFundCalculator : IHolidayFundCalculator
{
    private const double ExpectedMonthlyHours = 150.0;
    private const decimal IncomeTaxRate = 0.0933m;
    private const decimal ZusAmount = 3261.0m;

    public HolidayFundCalculationResult Calculate(InvoiceData invoiceData)
    {
        var expectedGrossSalary = (decimal)(invoiceData.HourlyRate * ExpectedMonthlyHours);
        var actualGrossSalary = invoiceData.Total.Net; // Which should be close to hourlyRate * actualHours, maybe plus additional services

        var expectedNetIncome = expectedGrossSalary - (expectedGrossSalary * IncomeTaxRate) - ZusAmount;
        var actualNetIncome = (decimal)actualGrossSalary - ((decimal)actualGrossSalary * IncomeTaxRate) - ZusAmount;

        var fundActionAmount = actualNetIncome - expectedNetIncome;

        return new HolidayFundCalculationResult
        {
            ExpectedNetIncome = expectedNetIncome,
            ActualNetIncome = actualNetIncome,
            FundActionAmount = fundActionAmount
        };
    }
}
