using FluentAssertions;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services;

namespace WaAccount.Invoices.Tests.Unit;

public class HolidayFundCalculatorTests
{
    private readonly HolidayFundCalculator _calculator;

    public HolidayFundCalculatorTests()
    {
        _calculator = new HolidayFundCalculator();
    }

    [Fact]
    public void Calculate_Given150Hours_ShouldResultInZeroFundAction()
    {
        var invoiceData = new InvoiceData(
            InvoiceNumber: "1/01/2026",
            InvoiceDate: new DateTime(2026, 1, 31),
            SaleDate: new DateTime(2026, 1, 31),
            PaymentDueBy: new DateTime(2026, 2, 14),
            HourlyRate: new Amount(200),
            ManagementHours: 30, // 20%
            CodingHours: 120, // 80%
            AdditionalServices: null,
            PurchaseNumber: "PO-001");

        var result = _calculator.Calculate(invoiceData);

        result.EstimatedBaselineNetIncome.Should().Be(200 * 150 - (200 * 150 * 0.0933m) - 3261m);
        result.EstimatedCurrentNetIncome.Should().Be(result.EstimatedBaselineNetIncome);
        result.EstimatedFundActionAmount.Should().Be(0);
    }

    [Fact]
    public void Calculate_Given170Hours_ShouldResultInPositiveFundAction()
    {
        var invoiceData = new InvoiceData(
            InvoiceNumber: "1/01/2026",
            InvoiceDate: new DateTime(2026, 1, 31),
            SaleDate: new DateTime(2026, 1, 31),
            PaymentDueBy: new DateTime(2026, 2, 14),
            HourlyRate: new Amount(200),
            ManagementHours: 34,
            CodingHours: 136,
            AdditionalServices: null,
            PurchaseNumber: "PO-001");

        var result = _calculator.Calculate(invoiceData);

        var expectedGross = 150m * 200m;
        var actualGross = 170m * 200m;
        var diffGross = actualGross - expectedGross;
        var expectedFundAmount = diffGross - (diffGross * 0.0933m);

        result.EstimatedFundActionAmount.Should().Be(expectedFundAmount);
        result.EstimatedFundActionAmount.Should().BeGreaterThan(0);
        result.FundActionPercentage.Should().BeApproximately((double)(20m / 170m) * 100.0, 0.0001);
    }

    [Fact]
    public void Calculate_Given130Hours_ShouldResultInNegativeFundAction()
    {
        var invoiceData = new InvoiceData(
            InvoiceNumber: "1/01/2026",
            InvoiceDate: new DateTime(2026, 1, 31),
            SaleDate: new DateTime(2026, 1, 31),
            PaymentDueBy: new DateTime(2026, 2, 14),
            HourlyRate: new Amount(200),
            ManagementHours: 26,
            CodingHours: 104,
            AdditionalServices: null,
            PurchaseNumber: "PO-001");

        var result = _calculator.Calculate(invoiceData);

        var expectedGross = 150m * 200m;
        var actualGross = 130m * 200m;
        var diffGross = actualGross - expectedGross;
        var expectedFundAmount = diffGross - (diffGross * 0.0933m);

        result.EstimatedFundActionAmount.Should().Be(expectedFundAmount);
        result.EstimatedFundActionAmount.Should().BeLessThan(0);
        result.FundActionPercentage.Should().BeApproximately(-(double)(20m / 130m) * 100.0, 0.0001);
    }
}
