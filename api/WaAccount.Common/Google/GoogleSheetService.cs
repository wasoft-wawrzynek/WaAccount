using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Microsoft.Extensions.Logging;

namespace WaAccount.Common.Google;

/// <summary>
/// A tab of a spreadsheet, in the order the spreadsheet shows it.
/// </summary>
public record SheetTab(string Title, int SheetId);

public interface IGoogleSheetService
{
    /// <summary>
    /// Returns the value of one cell in A1 notation including the sheet name (e.g. "2026!A1"), or null when the cell is empty.
    /// </summary>
    Task<string?> GetCellValueByA1NotationAsync(string spreadsheetId, string a1Notation);

    /// <summary>
    /// Returns the values of a range (e.g. "A1:B5") in the named sheet, row by row, or null when the range is empty.
    /// </summary>
    Task<IList<IList<object>>?> GetRangeValuesAsync(string spreadsheetId, string sheetName, string range);

    /// <summary>
    /// Returns the spreadsheet's tabs in display order.
    /// </summary>
    Task<IReadOnlyList<SheetTab>> GetSheetTabsAsync(string spreadsheetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the rows starting at the A1 range (e.g. "'Tab name'!A1"); values are parsed as if typed by a user, so formulas work.
    /// </summary>
    Task UpdateValuesAsync(string spreadsheetId, string a1Range, IList<IList<object>> values, CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies structural and formatting requests (tabs, merges, formats) in one batch.
    /// </summary>
    Task BatchUpdateAsync(string spreadsheetId, IList<Request> requests, CancellationToken cancellationToken = default);
}

public class GoogleSheetService(ILogger<GoogleSheetService> logger, IGoogleServiceFactory googleServiceFactory) : IGoogleSheetService, IDisposable
{
    private readonly Lazy<SheetsService> _sheetsService = new(googleServiceFactory.CreateSheetsService);

    public async Task<string?> GetCellValueByA1NotationAsync(string spreadsheetId, string a1Notation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(spreadsheetId);
        ArgumentException.ThrowIfNullOrWhiteSpace(a1Notation);

        var values = await GetValuesAsync(spreadsheetId, a1Notation);
        var firstRow = values?[0];
        if (firstRow is null || firstRow.Count == 0)
        {
            logger.LogWarning("Cell {Cell} is empty", a1Notation);
            return null;
        }

        return firstRow[0]?.ToString();
    }

    public async Task<IList<IList<object>>?> GetRangeValuesAsync(string spreadsheetId, string sheetName, string range)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(spreadsheetId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sheetName);
        ArgumentException.ThrowIfNullOrWhiteSpace(range);

        return await GetValuesAsync(spreadsheetId, $"{sheetName}!{range}");
    }

    public async Task<IReadOnlyList<SheetTab>> GetSheetTabsAsync(string spreadsheetId, CancellationToken cancellationToken = default)
    {
        var request = _sheetsService.Value.Spreadsheets.Get(spreadsheetId);
        request.Fields = "sheets(properties(sheetId,title))";

        var spreadsheet = await request.ExecuteAsync(cancellationToken);
        return [.. (spreadsheet.Sheets ?? []).Select(sheet => new SheetTab(sheet.Properties?.Title ?? string.Empty, sheet.Properties?.SheetId ?? 0))];
    }

    public async Task UpdateValuesAsync(string spreadsheetId, string a1Range, IList<IList<object>> values, CancellationToken cancellationToken = default)
    {
        var request = _sheetsService.Value.Spreadsheets.Values.Update(new ValueRange { Values = values }, spreadsheetId, a1Range);
        request.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
        await request.ExecuteAsync(cancellationToken);
    }

    public async Task BatchUpdateAsync(string spreadsheetId, IList<Request> requests, CancellationToken cancellationToken = default)
    {
        await _sheetsService.Value.Spreadsheets.BatchUpdate(new BatchUpdateSpreadsheetRequest { Requests = requests }, spreadsheetId).ExecuteAsync(cancellationToken);
    }

    public void Dispose()
    {
        if (_sheetsService.IsValueCreated)
        {
            _sheetsService.Value.Dispose();
        }
    }

    private async Task<IList<IList<object>>?> GetValuesAsync(string spreadsheetId, string a1Range)
    {
        try
        {
            var response = await _sheetsService.Value.Spreadsheets.Values.Get(spreadsheetId, a1Range).ExecuteAsync();
            if (response?.Values is null || response.Values.Count == 0)
            {
                logger.LogWarning("No data found in range {Range}", a1Range);
                return null;
            }

            return response.Values;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching values from spreadsheet {SpreadsheetId}, range: {Range}", spreadsheetId, a1Range);
            throw;
        }
    }
}
