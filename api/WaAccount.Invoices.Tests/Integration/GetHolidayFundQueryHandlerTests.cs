using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Queries;
using WaAccount.Invoices.Services;

namespace WaAccount.Invoices.Tests.Integration;

public class GetHolidayFundQueryHandlerTests
{
    private const int Year = 2026;
    private const int Month = 3;
    private const string PurchaseNumber = "PO-2026-001";

    private readonly IInvoiceDataProvider _invoiceDataProvider = Substitute.For<IInvoiceDataProvider>();
    private readonly GetHolidayFundQueryHandler _handler;

    public GetHolidayFundQueryHandlerTests()
    {
        var options = Options.Create(new InvoicesOptions
        {
            PurchaseNumber = PurchaseNumber,
            Resend = new ResendSettings { ApiKey = "fake" },
            RecipientEmail = "test@example.com",
            RecipientName = "Test",
            BaseFolderId = "folder-1",
            SpreadsheetId = "spread-1"
        });

        var logger = Substitute.For<ILogger<GetHolidayFundQueryHandler>>();
        var calculator = new HolidayFundCalculator(); 

        _handler = new GetHolidayFundQueryHandler(logger, _invoiceDataProvider, calculator, options);
    }

    [Fact]
    public async Task Handle_TimeLogNotReady_ReturnsNull()
    {
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(false);

        var result = await _handler.Handle(new GetHolidayFundQuery(Year, Month), CancellationToken.None);

        result.Should().BeNull();
        await _invoiceDataProvider.DidNotReceive().GetInvoiceDataAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_TimeLogReady_ReturnsCalculatedFund()
    {
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(true);
        var invoiceData = new InvoiceData(
            InvoiceNumber: $"1/{Month:D2}/{Year}",
            InvoiceDate: new DateTime(Year, Month, 31),
            SaleDate: new DateTime(Year, Month, 31),
            PaymentDueBy: new DateTime(Year, Month + 1, 14),
            HourlyRate: new Amount(200),
            ManagementHours: 20,
            CodingHours: 80,
            AdditionalServices: null,
            PurchaseNumber: PurchaseNumber);

        _invoiceDataProvider.GetInvoiceDataAsync(Year, Month, PurchaseNumber).Returns(invoiceData);

        var result = await _handler.Handle(new GetHolidayFundQuery(Year, Month), CancellationToken.None);

        result.Should().NotBeNull();
        
        var expectedGross = 150m * 200m;
        var actualGross = 100m * 200m;
        var expectedNet = expectedGross - (expectedGross * 0.0933m) - 3261m;
        var actualNet = actualGross - (actualGross * 0.0933m) - 3261m;
        
        result!.EstimatedBaselineNetIncome.Should().Be(expectedNet);
        result.EstimatedCurrentNetIncome.Should().Be(actualNet);
        result.BaselineGrossIncome.Should().Be(expectedGross);
        result.CurrentGrossIncome.Should().Be(actualGross);
        result.GrossIncomePercentage.Should().BeApproximately(66.66, 0.01); // 100 / 150
        result.EstimatedFundActionAmount.Should().Be(actualNet - expectedNet);
        result.FundActionPercentage.Should().BeApproximately(Math.Abs((double)(actualNet - expectedNet)) / (double)actualNet * 100, 0.01);
    }

    [Fact]
    public async Task Handle_InvoiceDataProviderThrows_ReturnsNullAndDoesNotThrow()
    {
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(true);
        _invoiceDataProvider.GetInvoiceDataAsync(Year, Month, PurchaseNumber).ThrowsAsync(new Exception("API Error"));

        var result = await _handler.Handle(new GetHolidayFundQuery(Year, Month), CancellationToken.None);

        result.Should().BeNull();
    }
}
