using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Queries;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Tests.Integration;

public class GetInvoiceStatusQueryHandlerTests
{
    private const int Year = 2026;
    private const int Month = 11;
    private const string BaseFolderId = "test-folder-id";
    private const string SpreadsheetId = "test-spreadsheet-id";
    private const string PurchaseNumber = "PO-2026-001";

    private readonly IInvoiceDataProvider _invoiceDataProvider = Substitute.For<IInvoiceDataProvider>();
    private readonly IGoogleDriveService _cloudStorageService = Substitute.For<IGoogleDriveService>();
    private readonly GetInvoiceStatusQueryHandler _handler;

    public GetInvoiceStatusQueryHandlerTests()
    {
        var options = Options.Create(new InvoicesOptions
        {
            BaseFolderId = BaseFolderId,
            PurchaseNumber = PurchaseNumber,
            SpreadsheetId = SpreadsheetId,
            RecipientEmail = "recipient@example.com",
            RecipientName = "Recipient",
            Resend = new ResendSettings
            {
                ApiKey = "test-key",
                InvoiceTemplateId = Guid.NewGuid(),
                ReminderTemplateId = Guid.NewGuid(),
                FromEmail = "sender@example.com",
                FromName = "Sender"
            }
        });

        _handler = new GetInvoiceStatusQueryHandler(
            Substitute.For<ILogger<GetInvoiceStatusQueryHandler>>(),
            _invoiceDataProvider,
            _cloudStorageService,
            options);
    }

    [Fact]
    public async Task Handle_TimeLogNotReady_ReturnsReadinessDetailsAndDoesNotBuildInvoicePreview()
    {
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.GetTimeLogReadiness(Year, Month).Returns(new TimeLogReadiness(
            HourlyRate: 192.92,
            ManagementHours: 23,
            CodingHours: 17,
            BusinessDaysTotal: 20,
            BusinessDaysCompleted: 18,
            MissingBusinessDates: [new DateOnly(Year, Month, 20), new DateOnly(Year, Month, 23)]));

        var result = await _handler.Handle(new GetInvoiceStatusQuery(Year, Month), CancellationToken.None);

        result.IsTimeLogReady.Should().BeFalse();
        result.Invoice.Should().BeNull();

        result.TimeLogReadiness.Should().NotBeNull();
        result.TimeLogReadiness!.BusinessDaysTotal.Should().Be(20);
        result.TimeLogReadiness.BusinessDaysCompleted.Should().Be(18);
        result.TimeLogReadiness.MissingDates.Should().Equal("2026-11-20", "2026-11-23");

        await _invoiceDataProvider.DidNotReceive().GetInvoiceDataAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_TimeLogReady_ReturnsInvoicePreviewAndReadinessDetails()
    {
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.GetTimeLogReadiness(Year, Month).Returns(new TimeLogReadiness(
            HourlyRate: 192.92,
            ManagementHours: 20,
            CodingHours: 80,
            BusinessDaysTotal: 20,
            BusinessDaysCompleted: 20,
            MissingBusinessDates: []));

        var invoiceData = new InvoiceData(
            InvoiceNumber: $"1/{Month:D2}/{Year}",
            InvoiceDate: new DateTime(Year, Month, 30),
            SaleDate: new DateTime(Year, Month, 30),
            PaymentDueBy: new DateTime(Year, Month + 1, 14),
            HourlyRate: new Amount(192.92),
            ManagementHours: 20,
            CodingHours: 80,
            AdditionalServices: null,
            PurchaseNumber: PurchaseNumber);

        _invoiceDataProvider.GetInvoiceDataAsync(Year, Month, PurchaseNumber).Returns(invoiceData);

        var result = await _handler.Handle(new GetInvoiceStatusQuery(Year, Month), CancellationToken.None);

        result.IsTimeLogReady.Should().BeTrue();

        result.TimeLogReadiness.Should().NotBeNull();
        result.TimeLogReadiness!.BusinessDaysTotal.Should().Be(20);
        result.TimeLogReadiness.BusinessDaysCompleted.Should().Be(20);
        result.TimeLogReadiness.MissingDates.Should().BeEmpty();

        result.Invoice.Should().NotBeNull();
        result.Invoice!.InvoiceNumber.Should().Be(invoiceData.InvoiceNumber);
        result.Invoice.ManagementHours.Should().Be(invoiceData.ManagementHours);
        result.Invoice.CodingHours.Should().Be(invoiceData.CodingHours);
    }
}
