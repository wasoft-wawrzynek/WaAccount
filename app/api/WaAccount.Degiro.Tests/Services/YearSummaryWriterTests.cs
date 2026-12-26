using FluentAssertions;
using Google.Apis.Sheets.v4.Data;
using Microsoft.Extensions.Options;
using NSubstitute;
using WaAccount.Common.Google;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Services.Export;

namespace WaAccount.Degiro.Tests.Services;

public class YearSummaryWriterTests
{
    private const string BaseFolderId = "base-folder";
    private const string TargetFolderId = "target-folder";
    private const string SpreadsheetId = "spreadsheet-id";

    private readonly IGoogleDriveService _drive = Substitute.For<IGoogleDriveService>();
    private readonly IGoogleSheetService _sheets = Substitute.For<IGoogleSheetService>();

    public YearSummaryWriterTests()
    {
        _sheets.GetSheetTabsAsync(SpreadsheetId, Arg.Any<CancellationToken>()).Returns(
            [new SheetTab("Arkusz1", 0)],
            [new SheetTab("Sprzedaże", 0), new SheetTab("Dywidendy", 11), new SheetTab("Opłaty", 12), new SheetTab("Straty z lat ubiegłych", 13), new SheetTab("Rozliczenie PIT-38", 14)]);
    }

    [Fact]
    public async Task WriteAsync_CreatesSpreadsheetAtResolvedPath_AndReturnsItsId()
    {
        _drive.FindFolderPathAsync(BaseFolderId, IsPath("2025", "Degiro"), true).Returns(TargetFolderId);
        _drive.CreateSpreadsheetAsync(TargetFolderId, "Degiro_rozliczenie_2025", Arg.Any<CancellationToken>()).Returns(SpreadsheetId);

        var spreadsheetId = await CreateWriter("/{year}/Degiro/Degiro_rozliczenie_{year}").WriteAsync(EmptyYear(2025), CancellationToken.None);

        spreadsheetId.Should().Be(SpreadsheetId);
    }

    [Fact]
    public async Task WriteAsync_ResolvesMacroCaseInsensitivelyAndAcceptsBackslashes()
    {
        _drive.FindFolderPathAsync(BaseFolderId, IsPath("2025", "PIT"), true).Returns(TargetFolderId);
        _drive.CreateSpreadsheetAsync(TargetFolderId, "Summary", Arg.Any<CancellationToken>()).Returns(SpreadsheetId);

        var spreadsheetId = await CreateWriter("{YEAR}\\PIT\\Summary").WriteAsync(EmptyYear(2025), CancellationToken.None);

        spreadsheetId.Should().Be(SpreadsheetId);
    }

    [Fact]
    public async Task WriteAsync_RenamesFirstTabAddsFourTabsAndWritesAllFive()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns(TargetFolderId);
        _drive.CreateSpreadsheetAsync(TargetFolderId, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(SpreadsheetId);

        await CreateWriter("/{year}/Summary").WriteAsync(EmptyYear(2025), CancellationToken.None);

        await _sheets.Received(1).BatchUpdateAsync(SpreadsheetId, Arg.Is<IList<Request>>(requests =>
            requests.Count == 5 &&
            requests[0].UpdateSheetProperties.Properties.Title == "Sprzedaże" &&
            requests.Skip(1).Select(r => r.AddSheet.Properties.Title).SequenceEqual(new[] { "Dywidendy", "Opłaty", "Straty z lat ubiegłych", "Rozliczenie PIT-38" })), Arg.Any<CancellationToken>());
        foreach (var range in new[] { "Sprzedaże!A1", "Dywidendy!A1", "Opłaty!A1", "'Straty z lat ubiegłych'!A1", "'Rozliczenie PIT-38'!A1" })
        {
            await _sheets.Received(1).UpdateValuesAsync(SpreadsheetId, range, Arg.Any<IList<IList<object>>>(), Arg.Any<CancellationToken>());
        }
    }

    [Theory]
    [InlineData("/{year}/{month}/Summary", "unknown macros")]
    [InlineData("/", "must include at least spreadsheet name")]
    public async Task WriteAsync_InvalidPathFormat_ThrowsWithoutTouchingDrive(string pathFormat, string expectedMessagePart)
    {
        var act = () => CreateWriter(pathFormat).WriteAsync(EmptyYear(2025), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"*{expectedMessagePart}*");
        await _drive.DidNotReceive().FindFolderPathAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task WriteAsync_MissingBaseFolderId_Throws()
    {
        var act = () => CreateWriter("/{year}/Summary", baseFolderId: "").WriteAsync(EmptyYear(2025), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*base folder id is missing*");
    }

    [Fact]
    public async Task WriteAsync_FolderPathUnreachable_Throws()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns((string?)null);

        var act = () => CreateWriter("/{year}/Degiro/Summary").WriteAsync(EmptyYear(2025), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Could not access or create target folder*");
    }

    [Fact]
    public async Task WriteAsync_SpreadsheetNotCreated_Throws()
    {
        _drive.FindFolderPathAsync(BaseFolderId, Arg.Any<IReadOnlyList<string>>(), true).Returns(TargetFolderId);
        _drive.CreateSpreadsheetAsync(TargetFolderId, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((string?)null);

        var act = () => CreateWriter("/{year}/Summary").WriteAsync(EmptyYear(2025), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Could not access or create target spreadsheet.");
    }

    private YearSummaryWriter CreateWriter(string pathFormat, string baseFolderId = BaseFolderId) =>
        new(Options.Create(new DegiroOptions { ConnectionString = "unused", BaseFolderId = baseFolderId, PitExportPathFormat = pathFormat }), _drive, _sheets);

    private static YearSummaryData EmptyYear(int year) => new(year, [], [], [], []);

    private static IReadOnlyList<string> IsPath(params string[] segments) => Arg.Is<IReadOnlyList<string>>(path => path.SequenceEqual(segments));
}
