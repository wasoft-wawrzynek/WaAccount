using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;

namespace WaAccount.Invoices.Services;

public interface IHolidayFundCalculator
{
    HolidayFundCalculationResult Calculate(InvoiceData invoiceData);
}

public class HolidayFundCalculator : IHolidayFundCalculator
{
    private const double ExpectedMonthlyHours = 150.0;
    private static readonly Amount IncomeCost = new Amount(300);

    private const decimal IncomeTaxRate = 0.0933m;
    private const decimal ZusAmount = 3261.0m;

    public HolidayFundCalculationResult Calculate(InvoiceData invoiceData)
    {
        var expectedGrossIncome = (decimal)invoiceData.HourlyRate.Gross * (decimal)ExpectedMonthlyHours;
        var actualGrossIncome = (decimal)(invoiceData.Total - IncomeCost).Gross;

        var fundActionAmount = Math.Round(actualGrossIncome - expectedGrossIncome);
        var fundActionPercentage = actualGrossIncome > 0 
            ? (double)(Math.Abs(fundActionAmount) / actualGrossIncome) * 100.0 
            : 0.0;

        var grossIncomePercentage = expectedGrossIncome > 0 
            ? (double)(actualGrossIncome / expectedGrossIncome) * 100.0 
            : 0.0;

        var expectedNetIncome = expectedGrossIncome - (expectedGrossIncome * IncomeTaxRate) - ZusAmount;
        var actualNetIncome = actualGrossIncome - (actualGrossIncome * IncomeTaxRate) - ZusAmount;

        return new HolidayFundCalculationResult
        {
            BaselineGrossIncome = expectedGrossIncome,
            CurrentGrossIncome = actualGrossIncome,
            GrossIncomePercentage = grossIncomePercentage,
            EstimatedBaselineNetIncome = expectedNetIncome,
            EstimatedCurrentNetIncome = actualNetIncome,
            EstimatedFundActionAmount = fundActionAmount,
            FundActionPercentage = fundActionPercentage
        };
    }
}
