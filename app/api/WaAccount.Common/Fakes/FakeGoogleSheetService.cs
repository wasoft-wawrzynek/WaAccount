using System.Text.Json;
using System.Text.RegularExpressions;
using Google.Apis.Sheets.v4.Data;
using WaAccount.Common.ExternalServices;
using WaAccount.Common.Google;

namespace WaAccount.Common.Fakes;

/// <summary>
/// Google Sheets on the local disk. Reads come from the seed fixture <c>.local/fixtures/sheets/&lt;spreadsheetId&gt;.json</c> (tab title → rows from A1);
/// writes and tab changes go to <c>.local/outbox/sheets/&lt;spreadsheetId&gt;/</c>. Formatting requests are accepted and ignored.
/// </summary>
public partial class FakeGoogleSheetService(LocalDirectory localDirectory) : IGoogleSheetService
{
    private const string TabsFileName = "_tabs.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task<string?> GetCellValueByA1NotationAsync(string spreadsheetId, string a1Notation)
    {
        var (sheetName, range) = SplitSheetAndRange(a1Notation);
        var cell = ParseCell(range);
        var rows = await ReadFixtureTabAsync(spreadsheetId, sheetName);

        var value = CellAt(rows, cell.Row, cell.Column);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public async Task<IList<IList<object>>?> GetRangeValuesAsync(string spreadsheetId, string sheetName, string range)
    {
        var parts = range.Split(':');
        var start = ParseCell(parts[0]);
        var end = parts.Length > 1 ? ParseCell(parts[1]) : start;
        var rows = await ReadFixtureTabAsync(spreadsheetId, sheetName);

        var result = new List<IList<object>>();
        for (var row = start.Row; row <= end.Row; row++)
        {
            var cells = Enumerable.Range(start.Column, end.Column - start.Column + 1).Select(column => CellAt(rows, row, column) ?? string.Empty).ToList();
            while (cells.Count > 0 && cells[^1].Length == 0)
            {
                cells.RemoveAt(cells.Count - 1);
            }

            result.Add([.. cells.Cast<object>()]);
        }

        while (result.Count > 0 && result[^1].Count == 0)
        {
            result.RemoveAt(result.Count - 1);
        }

        return result.Count == 0 ? null : result;
    }

    public async Task<IReadOnlyList<SheetTab>> GetSheetTabsAsync(string spreadsheetId, CancellationToken cancellationToken = default)
    {
        var tabsFile = Path.Combine(OutboxFolder(spreadsheetId), TabsFileName);
        if (File.Exists(tabsFile))
        {
            return JsonSerializer.Deserialize<List<SheetTab>>(await File.ReadAllTextAsync(tabsFile, cancellationToken)) ?? [];
        }

        if (File.Exists(FixturePath(spreadsheetId)))
        {
            var fixture = await ReadFixtureAsync(spreadsheetId);
            return [.. fixture.Keys.Select((title, index) => new SheetTab(title, index))];
        }

        return [new SheetTab("Arkusz1", 0)];
    }

    public async Task UpdateValuesAsync(string spreadsheetId, string a1Range, IList<IList<object>> values, CancellationToken cancellationToken = default)
    {
        var (sheetName, _) = SplitSheetAndRange(a1Range);
        var folder = OutboxFolder(spreadsheetId);
        Directory.CreateDirectory(folder);

        var content = JsonSerializer.Serialize(new { range = a1Range, values }, JsonOptions);
        await File.WriteAllTextAsync(Path.Combine(folder, $"{LocalDirectory.SafeSegment(sheetName)}.json"), content, cancellationToken);
    }

    public async Task BatchUpdateAsync(string spreadsheetId, IList<Request> requests, CancellationToken cancellationToken = default)
    {
        var tabs = (await GetSheetTabsAsync(spreadsheetId, cancellationToken)).ToList();
        foreach (var request in requests)
        {
            if (request.UpdateSheetProperties?.Properties is { Title: not null } renamed)
            {
                var index = tabs.FindIndex(tab => tab.SheetId == (renamed.SheetId ?? 0));
                if (index >= 0)
                {
                    tabs[index] = tabs[index] with { Title = renamed.Title };
                }
            }
            else if (request.AddSheet?.Properties?.Title is { } title)
            {
                tabs.Add(new SheetTab(title, tabs.Count == 0 ? 0 : tabs.Max(tab => tab.SheetId) + 1));
            }
        }

        var folder = OutboxFolder(spreadsheetId);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, TabsFileName), JsonSerializer.Serialize(tabs, JsonOptions), cancellationToken);
    }

    private string FixturePath(string spreadsheetId) => Path.Combine(localDirectory.Fixtures, "sheets", $"{LocalDirectory.SafeSegment(spreadsheetId)}.json");

    private string OutboxFolder(string spreadsheetId) => Path.Combine(localDirectory.Outbox, "sheets", LocalDirectory.SafeSegment(spreadsheetId));

    private async Task<Dictionary<string, List<List<string?>>>> ReadFixtureAsync(string spreadsheetId)
    {
        var path = FixturePath(spreadsheetId);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"No Google Sheets fixture at {path}. Seed the local stack first (WaAccount.LocalSeed).");
        }

        return JsonSerializer.Deserialize<Dictionary<string, List<List<string?>>>>(await File.ReadAllTextAsync(path)) ?? [];
    }

    private async Task<List<List<string?>>> ReadFixtureTabAsync(string spreadsheetId, string sheetName)
    {
        var fixture = await ReadFixtureAsync(spreadsheetId);
        return fixture.TryGetValue(sheetName, out var rows) ? rows : [];
    }

    private static string? CellAt(List<List<string?>> rows, int row, int column) => row < rows.Count && column < rows[row].Count ? rows[row][column] : null;

    private static (string SheetName, string Range) SplitSheetAndRange(string a1Notation)
    {
        var separator = a1Notation.LastIndexOf('!');
        if (separator <= 0)
        {
            throw new NotSupportedException($"The fake Sheets service needs a sheet name in the A1 notation: {a1Notation}");
        }

        var sheetName = a1Notation[..separator];
        if (sheetName.Length > 1 && sheetName.StartsWith('\'') && sheetName.EndsWith('\''))
        {
            sheetName = sheetName[1..^1].Replace("''", "'");
        }

        return (sheetName, a1Notation[(separator + 1)..]);
    }

    private static (int Row, int Column) ParseCell(string cell)
    {
        var match = CellPattern().Match(cell);
        if (!match.Success)
        {
            throw new NotSupportedException($"The fake Sheets service supports single cells like B2 only, got: {cell}");
        }

        var column = match.Groups[1].Value.Aggregate(0, (value, letter) => value * 26 + (letter - 'A' + 1)) - 1;
        return (int.Parse(match.Groups[2].Value) - 1, column);
    }

    [GeneratedRegex("^([A-Z]+)([0-9]+)$")]
    private static partial Regex CellPattern();
}
