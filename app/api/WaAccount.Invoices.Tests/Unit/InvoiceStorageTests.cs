using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using WaAccount.Common.Google;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services.Storage;

namespace WaAccount.Invoices.Tests.Unit;

public class InvoiceStorageTests
{
    private const string BaseFolderId = "base-folder";
    private const string MonthFolderId = "month-folder";
    private const string PdfMimeType = "application/pdf";
    private const string FileUrl = "https://drive.google.com/file/invoice";

    private readonly IGoogleDriveService _drive = Substitute.For<IGoogleDriveService>();
    private readonly InvoiceStorage _storage;

    public InvoiceStorageTests()
    {
        _storage = new InvoiceStorage(Substitute.For<ILogger<InvoiceStorage>>(), _drive);
    }

    [Fact]
    public async Task UploadInvoiceAsync_UploadsPdfIntoYearMonthIncomeFolder_AndReturnsFileUrl()
    {
        var invoice = CreateInvoice(2026, 3);
        var pdf = new byte[] { 1, 2, 3 };
        _drive.FindFolderPathAsync(BaseFolderId, IsPath("2026", "2026.03", "Przychód"), true).Returns(MonthFolderId);
        _drive.UploadFileAsync(MonthFolderId, "Faktura_1_03_2026.pdf", PdfMimeType, pdf).Returns("file-id");
        _drive.GetFileUrlAsync("file-id").Returns(FileUrl);

        var result = await _storage.UploadInvoiceAsync(pdf, invoice, BaseFolderId);

        result.Success.Should().BeTrue();
        result.FileUrl.Should().Be(FileUrl);
    }

    [Fact]
    public async Task UploadInvoiceAsync_WhenFolderPathCannotBeCreated_ReturnsFailure()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns((string?)null);

        var result = await _storage.UploadInvoiceAsync([1], CreateInvoice(2026, 3), BaseFolderId);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Failed to create or find target folder path");
        await _drive.DidNotReceive().UploadFileAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<byte[]>());
    }

    [Fact]
    public async Task UploadInvoiceAsync_WhenUploadDoesNotComplete_ReturnsFailure()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns(MonthFolderId);
        _drive.UploadFileAsync(MonthFolderId, Arg.Any<string>(), PdfMimeType, Arg.Any<byte[]>()).Returns((string?)null);

        var result = await _storage.UploadInvoiceAsync([1], CreateInvoice(2026, 3), BaseFolderId);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Failed to upload file");
    }

    [Fact]
    public async Task UploadInvoiceAsync_WhenDriveThrows_ReturnsFailureWithExceptionMessage()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns(MonthFolderId);
        _drive.UploadFileAsync(MonthFolderId, Arg.Any<string>(), PdfMimeType, Arg.Any<byte[]>()).ThrowsAsync(new IOException("Drive quota exceeded"));

        var result = await _storage.UploadInvoiceAsync([1], CreateInvoice(2026, 3), BaseFolderId);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Drive quota exceeded");
    }

    [Fact]
    public async Task GetInvoiceFileUrlAsync_LooksUpWithoutCreatingFolders_AndReturnsUrlOfCurrentName()
    {
        _drive.FindFolderPathAsync(BaseFolderId, IsPath("2026", "2026.03", "Przychód"), false).Returns(MonthFolderId);
        _drive.FindFileAsync(MonthFolderId, "Faktura_1_03_2026.pdf", PdfMimeType).Returns("file-id");
        _drive.GetFileUrlAsync("file-id").Returns(FileUrl);

        var url = await _storage.GetInvoiceFileUrlAsync(2026, 3, BaseFolderId);

        url.Should().Be(FileUrl);
        await _drive.DidNotReceive().FindFolderPathAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), true);
    }

    [Fact]
    public async Task GetInvoiceFileUrlAsync_WhenOnlyLegacyNameExists_ReturnsItsUrl()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), false).Returns(MonthFolderId);
        _drive.FindFileAsync(MonthFolderId, "Faktura_1_03_2026.pdf", PdfMimeType).Returns((string?)null);
        _drive.FindFileAsync(MonthFolderId, "Faktura_1_3_2026.pdf", PdfMimeType).Returns("legacy-id");
        _drive.GetFileUrlAsync("legacy-id").Returns(FileUrl);

        var url = await _storage.GetInvoiceFileUrlAsync(2026, 3, BaseFolderId);

        url.Should().Be(FileUrl);
    }

    [Fact]
    public async Task GetInvoiceFileUrlAsync_WhenFolderIsMissing_ReturnsNull()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), false).Returns((string?)null);
        _drive.FindFileAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns("unexpected");
        _drive.GetFileUrlAsync(Arg.Any<string>()).Returns(FileUrl);

        var url = await _storage.GetInvoiceFileUrlAsync(2026, 3, BaseFolderId);

        url.Should().BeNull();
    }

    [Fact]
    public async Task GetInvoiceFileUrlAsync_WhenLinkCannotBeRead_StillReportsTheExistingFile()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), false).Returns(MonthFolderId);
        _drive.FindFileAsync(MonthFolderId, "Faktura_1_03_2026.pdf", PdfMimeType).Returns("file-id");
        _drive.GetFileUrlAsync("file-id").Returns((string?)null);

        var url = await _storage.GetInvoiceFileUrlAsync(2026, 3, BaseFolderId);

        url.Should().Be("https://drive.google.com/file/d/file-id/view");
    }

    [Fact]
    public async Task GetInvoiceFileUrlAsync_WhenDriveThrows_Throws()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), false).ThrowsAsync(new HttpRequestException("offline"));

        var act = () => _storage.GetInvoiceFileUrlAsync(2026, 3, BaseFolderId);

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    private static IReadOnlyList<string> IsPath(params string[] segments) => Arg.Is<IReadOnlyList<string>>(path => path.SequenceEqual(segments));

    private static InvoiceData CreateInvoice(int year, int month) => new(
        InvoiceNumber: $"1/{month:D2}/{year}",
        InvoiceDate: new DateTime(year, month, 28),
        SaleDate: new DateTime(year, month, 28),
        PaymentDueBy: new DateTime(year, month, 28).AddDays(14),
        HourlyRate: new Amount(100),
        ManagementHours: 10,
        CodingHours: 10,
        AdditionalServices: null,
        PurchaseNumber: "PO-1");
}
