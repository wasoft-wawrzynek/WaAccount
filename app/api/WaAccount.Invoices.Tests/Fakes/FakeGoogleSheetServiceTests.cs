using System.Text.Json;
using FluentAssertions;
using WaAccount.Common.Fakes;

namespace WaAccount.Invoices.Tests.Fakes;

public sealed class FakeGoogleSheetServiceTests : IDisposable
{
    private const string SpreadsheetId = "time-log";

    private readonly TempLocalDirectory _local = new();
    private readonly FakeGoogleSheetService _sheets;

    public FakeGoogleSheetServiceTests()
    {
        _sheets = new FakeGoogleSheetService(_local.Directory);

        var wideRow = Enumerable.Range(0, 28).Select(i => $"c{i}").ToArray();
        WriteFixture(new Dictionary<string, string[][]>
        {
            ["2026"] = [["a", "b", "", ""], ["c", "d"], wideRow],
            ["Tab name"] = [["x"]]
        });
    }

    public void Dispose() => _local.Dispose();

    [Theory]
    [InlineData("2026!A1", "a")]
    [InlineData("2026!B2", "d")]
    [InlineData("2026!AB3", "c27")]
    [InlineData("'Tab name'!A1", "x")]
    public async Task GetCellValueByA1NotationAsync_ReturnsFixtureValue(string a1Notation, string expected)
    {
        var value = await _sheets.GetCellValueByA1NotationAsync(SpreadsheetId, a1Notation);

        value.Should().Be(expected);
    }

    [Theory]
    [InlineData("2026!C1")]
    [InlineData("2026!A9")]
    public async Task GetCellValueByA1NotationAsync_EmptyOrOutsideCell_ReturnsNull(string a1Notation)
    {
        var value = await _sheets.GetCellValueByA1NotationAsync(SpreadsheetId, a1Notation);

        value.Should().BeNull();
    }

    [Fact]
    public async Task GetRangeValuesAsync_ReturnsRowsTrimmedLikeTheSheetsApi()
    {
        var rows = await _sheets.GetRangeValuesAsync(SpreadsheetId, "2026", "B1:D2");

        rows.Should().NotBeNull();
        rows!.Select(row => row.Select(cell => cell.ToString()).ToArray()).Should().BeEquivalentTo(new[] { new[] { "b" }, new[] { "d" } }, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task GetRangeValuesAsync_RangeWithoutValues_ReturnsNull()
    {
        var rows = await _sheets.GetRangeValuesAsync(SpreadsheetId, "2026", "C1:D2");

        rows.Should().BeNull();
    }

    [Fact]
    public async Task GetCellValueByA1NotationAsync_MissingFixture_ThrowsWithItsPath()
    {
        var act = () => _sheets.GetCellValueByA1NotationAsync("unknown-sheet", "2026!A1");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*unknown-sheet.json*");
    }

    private void WriteFixture(Dictionary<string, string[][]> tabs)
    {
        var folder = Path.Combine(_local.Directory.Fixtures, "sheets");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, $"{SpreadsheetId}.json"), JsonSerializer.Serialize(tabs));
    }
}
