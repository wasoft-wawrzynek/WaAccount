using WaAccount.Common.Extensions;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;

namespace WaAccount.Invoices.Services;

public interface IHolidayFundCalculator
{
    /// <summary>
    /// Compares the month's gross income with the expected baseline (hourly rate x expected hours) and returns the amount to add to or take from the holiday fund.
    /// </summary>
    HolidayFundCalculationResult Calculate(InvoiceData invoiceData);
}

public class HolidayFundCalculator : IHolidayFundCalculator
{
    private const double ExpectedMonthlyHours = 150.0;
    private static readonly Amount IncomeCost = new Amount(300);

    public HolidayFundCalculationResult Calculate(InvoiceData invoiceData)
    {
        var expectedGrossIncome = (decimal)invoiceData.HourlyRate.Gross * (decimal)ExpectedMonthlyHours;
        var actualGrossIncome = (decimal)(invoiceData.Total - IncomeCost).Gross;

        var fundActionAmount = (actualGrossIncome - expectedGrossIncome).RoundToTens();

        var grossIncomePercentage = expectedGrossIncome > 0 
            ? (double)(actualGrossIncome / expectedGrossIncome) * 100.0 
            : 0.0;

        return new HolidayFundCalculationResult
        {
            BaselineGrossIncome = expectedGrossIncome,
            CurrentGrossIncome = actualGrossIncome,
            GrossIncomePercentage = grossIncomePercentage,
            FundActionAmount = fundActionAmount
        };
    }
}
