using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using WaAccount.Common.Google;
using WaAccount.Invoices.Commands;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Storage;

namespace WaAccount.Invoices.Tests.Integration;

public class ProcessInvoiceCommandTests
{
    private const int Year = 2026;
    private const int Month = 3;
    private const string BaseFolderId = "test-folder-id";
    private const string RecipientEmail = "recipient@example.com";
    private const string RecipientName = "Test Recipient";
    private const string PurchaseNumber = "PO-2026-001";
    private const string DriveFileUrl = "https://drive.google.com/file/test-invoice";

    private readonly IInvoiceDataProvider _invoiceDataProvider = Substitute.For<IInvoiceDataProvider>();
    private readonly IEmailService _emailService = Substitute.For<IEmailService>();
    private readonly IInvoiceStorage _cloudStorageService = Substitute.For<IInvoiceStorage>();
    private readonly IFileGenerator _fileGenerator = Substitute.For<IFileGenerator>();
    private readonly ProcessInvoiceCommandHandler _handler;

    public ProcessInvoiceCommandTests()
    {
        _handler = CreateHandler(_cloudStorageService);
    }

    private ProcessInvoiceCommandHandler CreateHandler(IInvoiceStorage storage)
    {
        var options = Options.Create(new InvoicesOptions
        {
            BaseFolderId = BaseFolderId,
            RecipientEmail = RecipientEmail,
            RecipientName = RecipientName,
            PurchaseNumber = PurchaseNumber,
            SpreadsheetId = "test-spreadsheet-id",
            Resend = new ResendSettings
            {
                ApiKey = "test-api-key",
                InvoiceTemplateId = Guid.NewGuid(),
                ReminderTemplateId = Guid.NewGuid(),
                FromEmail = "sender@example.com",
                FromName = "Test Sender"
            }
        });

        var deliveryService = new InvoiceDeliveryService(
            Substitute.For<ILogger<InvoiceDeliveryService>>(),
            _fileGenerator,
            _emailService,
            storage);

        return new ProcessInvoiceCommandHandler(
            Substitute.For<ILogger<ProcessInvoiceCommandHandler>>(),
            deliveryService,
            _emailService,
            storage,
            _invoiceDataProvider,
            options);
    }

    [Fact]
    public async Task Handle_TimeLogNotReady_SendsReminderAndDoesNotGenerateInvoice()
    {
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(false);
        _emailService.SendInvoiceReminderEmailAsync(RecipientEmail, RecipientName, Year, Month).Returns(true);

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        result.Should().BeOfType<ProcessInvoiceResult.ReminderSent>()
            .Which.RecipientEmail.Should().Be(RecipientEmail);

        await _invoiceDataProvider.DidNotReceive().GetInvoiceDataAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>());
        await _fileGenerator.DidNotReceive().GenerateInvoicePdfAsync(Arg.Any<InvoiceData>());
        await _cloudStorageService.DidNotReceive().UploadInvoiceAsync(Arg.Any<byte[]>(), Arg.Any<InvoiceData>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_TimeLogNotReady_ReminderFails_ReturnsReminderFailed()
    {
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(false);
        _emailService.SendInvoiceReminderEmailAsync(RecipientEmail, RecipientName, Year, Month).Returns(false);

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        result.Should().BeOfType<ProcessInvoiceResult.ReminderFailed>();
    }

    [Fact]
    public async Task Handle_TimeLogNotReady_ReminderThrows_ReturnsReminderFailed()
    {
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(false);
        _emailService.SendInvoiceReminderEmailAsync(RecipientEmail, RecipientName, Year, Month).ThrowsAsync(new Exception("SMTP error"));

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        result.Should().BeOfType<ProcessInvoiceResult.ReminderFailed>();
    }

    [Fact]
    public async Task Handle_AlreadyProcessed_ReturnsAlreadyProcessedWithoutFurtherAction()
    {
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns(DriveFileUrl);

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        result.Should().BeOfType<ProcessInvoiceResult.AlreadyProcessed>();

        await _invoiceDataProvider.DidNotReceive().IsTimeLogReady(Arg.Any<int>(), Arg.Any<int>());
        await _invoiceDataProvider.DidNotReceive().GetInvoiceDataAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_ExistingInvoiceCheckFails_DoesNotUploadOrSendAgain()
    {
        SetupSuccessFlow(CreateTestInvoiceData());
        var drive = Substitute.For<IGoogleDriveService>();
        drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), false).ThrowsAsync(new HttpRequestException("offline"));
        drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns("month-folder");
        drive.UploadFileAsync("month-folder", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<byte[]>()).Returns("file-id");
        var handler = CreateHandler(new InvoiceStorage(Substitute.For<ILogger<InvoiceStorage>>(), drive));

        var act = () => handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
        await drive.DidNotReceive().UploadFileAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<byte[]>());
        await _emailService.DidNotReceive().SendInvoiceEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<InvoiceData>(), Arg.Any<byte[]>());
    }

    [Fact]
    public async Task Handle_TimeLogReady_FetchesInvoiceDataWithCorrectParameters()
    {
        var invoiceData = CreateTestInvoiceData();
        SetupSuccessFlow(invoiceData);

        await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        await _invoiceDataProvider.Received(1).GetInvoiceDataAsync(Year, Month, PurchaseNumber);
    }

    [Fact]
    public async Task Handle_TimeLogReady_UploadsGeneratedPdfToDrive()
    {
        var invoiceData = CreateTestInvoiceData();
        var pdfBytes = new byte[] { 1, 2, 3 };
        SetupSuccessFlow(invoiceData, pdfBytes);

        await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        await _fileGenerator.Received(1).GenerateInvoicePdfAsync(invoiceData);
        await _cloudStorageService.Received(1).UploadInvoiceAsync(pdfBytes, invoiceData, BaseFolderId);
    }

    [Fact]
    public async Task Handle_TimeLogReady_SendsInvoiceEmail()
    {
        var invoiceData = CreateTestInvoiceData();
        var pdfBytes = new byte[] { 1, 2, 3 };
        SetupSuccessFlow(invoiceData, pdfBytes);

        await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        await _emailService.Received(1).SendInvoiceEmailAsync(RecipientEmail, RecipientName, invoiceData, pdfBytes);
    }

    [Fact]
    public async Task Handle_FullSuccessFlow_ReturnsSuccessWithDriveUrl()
    {
        var invoiceData = CreateTestInvoiceData();
        SetupSuccessFlow(invoiceData);

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        result.Should().BeOfType<ProcessInvoiceResult.Success>()
            .Which.DriveFileUrl.Should().Be(DriveFileUrl);
    }

    [Fact]
    public async Task Handle_DriveUploadFails_ReturnsUploadFailedAndDoesNotSendEmail()
    {
        var invoiceData = CreateTestInvoiceData();
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(true);
        _invoiceDataProvider.GetInvoiceDataAsync(Year, Month, PurchaseNumber).Returns(invoiceData);
        _fileGenerator.GenerateInvoicePdfAsync(invoiceData).Returns(new byte[] { 1, 2, 3 });
        _cloudStorageService.UploadInvoiceAsync(Arg.Any<byte[]>(), invoiceData, BaseFolderId)
            .Returns(CloudStorageResult.CreateFailure("Drive quota exceeded"));

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        result.Should().BeOfType<ProcessInvoiceResult.UploadFailed>()
            .Which.ErrorMessage.Should().Be("Drive quota exceeded");

        await _emailService.DidNotReceive().SendInvoiceEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<InvoiceData>(), Arg.Any<byte[]>());
    }

    [Fact]
    public async Task Handle_EmailSendingFails_ReturnsEmailFailedWithDriveUrl()
    {
        var invoiceData = CreateTestInvoiceData();
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(true);
        _invoiceDataProvider.GetInvoiceDataAsync(Year, Month, PurchaseNumber).Returns(invoiceData);
        _fileGenerator.GenerateInvoicePdfAsync(invoiceData).Returns(new byte[] { 1, 2, 3 });
        _cloudStorageService.UploadInvoiceAsync(Arg.Any<byte[]>(), invoiceData, BaseFolderId)
            .Returns(CloudStorageResult.CreateSuccess("file-id", DriveFileUrl));
        _emailService.SendInvoiceEmailAsync(RecipientEmail, RecipientName, invoiceData, Arg.Any<byte[]>()).Returns(false);

        var result = await _handler.Handle(new ProcessInvoiceCommand(Year, Month), CancellationToken.None);

        var emailFailed = result.Should().BeOfType<ProcessInvoiceResult.EmailFailed>().Subject;
        emailFailed.RecipientEmail.Should().Be(RecipientEmail);
        emailFailed.DriveFileUrl.Should().Be(DriveFileUrl);
    }

    private static InvoiceData CreateTestInvoiceData()
    {
        return new InvoiceData(
            InvoiceNumber: $"1/{Month:D2}/{Year}",
            InvoiceDate: new DateTime(Year, Month, 31),
            SaleDate: new DateTime(Year, Month, 31),
            PaymentDueBy: new DateTime(Year, Month + 1, 14),
            HourlyRate: new Amount(100),
            ManagementHours: 20,
            CodingHours: 80,
            AdditionalServices: null,
            PurchaseNumber: PurchaseNumber);
    }

    private void SetupSuccessFlow(InvoiceData invoiceData, byte[]? pdfBytes = null)
    {
        pdfBytes ??= new byte[] { 1, 2, 3 };
        _cloudStorageService.GetInvoiceFileUrlAsync(Year, Month, BaseFolderId).Returns((string?)null);
        _invoiceDataProvider.IsTimeLogReady(Year, Month).Returns(true);
        _invoiceDataProvider.GetInvoiceDataAsync(Year, Month, PurchaseNumber).Returns(invoiceData);
        _fileGenerator.GenerateInvoicePdfAsync(invoiceData).Returns(pdfBytes);
        _cloudStorageService.UploadInvoiceAsync(pdfBytes, invoiceData, BaseFolderId)
            .Returns(CloudStorageResult.CreateSuccess("file-id", DriveFileUrl));
        _emailService.SendInvoiceEmailAsync(RecipientEmail, RecipientName, invoiceData, pdfBytes).Returns(true);
    }
}
