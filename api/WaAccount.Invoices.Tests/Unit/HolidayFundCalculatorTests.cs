using FluentAssertions;
using WaAccount.Common.Extensions;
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

        var expectedGross = 150m * 200m * 1.23m;
        var actualGross = 150m * 200m - 300m; // IncomeCost is 300
        var diffGross = (actualGross * 1.23m - expectedGross).RoundToTens();

        result.FundActionAmount.Should().Be(diffGross);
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

        var expectedGross = 150m * 200m * 1.23m;
        var actualGross = 170m * 200m - 300m;
        var diffGross = (actualGross * 1.23m - expectedGross).RoundToTens();

        result.FundActionAmount.Should().Be(diffGross);
        result.FundActionAmount.Should().BeGreaterThan(0);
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

        var expectedGross = 150m * 200m * 1.23m;
        var actualGross = 130m * 200m - 300m;
        var diffGross = (actualGross * 1.23m - expectedGross).RoundToTens();

        result.FundActionAmount.Should().Be(diffGross);
        result.FundActionAmount.Should().BeLessThan(0);
    }
}
