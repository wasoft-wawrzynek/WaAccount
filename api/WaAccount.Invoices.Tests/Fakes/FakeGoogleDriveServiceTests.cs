using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using WaAccount.Common.Fakes;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services.Storage;

namespace WaAccount.Invoices.Tests.Fakes;

public sealed class FakeGoogleDriveServiceTests : IDisposable
{
    private readonly TempLocalDirectory _local = new();
    private readonly FakeGoogleDriveService _drive;

    public FakeGoogleDriveServiceTests()
    {
        _drive = new FakeGoogleDriveService(_local.Directory);
    }

    public void Dispose() => _local.Dispose();

    [Fact]
    public async Task FindFolderPathAsync_CreatesMissingFoldersOnlyWhenAsked()
    {
        var missing = await _drive.FindFolderPathAsync("base", ["2026", "2026.03"], false);
        var created = await _drive.FindFolderPathAsync("base", ["2026", "2026.03"], true);
        var found = await _drive.FindFolderPathAsync("base", ["2026", "2026.03"], false);

        missing.Should().BeNull();
        created.Should().NotBeNullOrEmpty();
        found.Should().Be(created);
        Directory.Exists(Path.Combine(_local.Directory.Outbox, "drive", "base", "2026", "2026.03")).Should().BeTrue();
    }

    [Fact]
    public async Task FindFolderPathAsync_WithoutParentFolder_ReturnsNull()
    {
        var folderId = await _drive.FindFolderPathAsync("", ["2026"], true);

        folderId.Should().BeNull();
    }

    [Fact]
    public async Task UploadFileAsync_WritesTheFile_ThatFindFileAndGetFileUrlReturn()
    {
        var folderId = await _drive.FindFolderPathAsync("<base id>", ["2026"], true);
        var content = new byte[] { 1, 2, 3 };

        var fileId = await _drive.UploadFileAsync(folderId!, "Faktura.pdf", "application/pdf", content);
        var foundId = await _drive.FindFileAsync(folderId!, "Faktura.pdf", "application/pdf");
        var url = await _drive.GetFileUrlAsync(fileId!);

        foundId.Should().Be(fileId);
        url.Should().StartWith("file:");
        File.ReadAllBytes(new Uri(url!).LocalPath).Should().Equal(content);
    }

    [Fact]
    public async Task FindFileAsync_WhenFileIsMissing_ReturnsNull()
    {
        var folderId = await _drive.FindFolderPathAsync("base", ["2026"], true);

        var fileId = await _drive.FindFileAsync(folderId!, "missing.pdf", "application/pdf");

        fileId.Should().BeNull();
    }

    [Fact]
    public async Task CreateSpreadsheetAsync_ReturnsAnId()
    {
        var folderId = await _drive.FindFolderPathAsync("base", ["2025"], true);

        var spreadsheetId = await _drive.CreateSpreadsheetAsync(folderId!, "Degiro_rozliczenie_2025");

        spreadsheetId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task InvoiceStorage_OnFakeDrive_FindsTheUploadedInvoice()
    {
        var storage = new InvoiceStorage(Substitute.For<ILogger<InvoiceStorage>>(), _drive);
        var invoice = new InvoiceData("1/03/2026", new DateTime(2026, 3, 31), new DateTime(2026, 3, 31), new DateTime(2026, 4, 14), new Amount(100), 10, 10, null, "PO-1");

        var upload = await storage.UploadInvoiceAsync([1, 2, 3], invoice, "base");
        var url = await storage.GetInvoiceFileUrlAsync(2026, 3, "base");

        upload.Success.Should().BeTrue();
        url.Should().Be(upload.FileUrl);
    }
}
