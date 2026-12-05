using Google.Apis.Sheets.v4;
using Microsoft.Extensions.Logging;

namespace WaAccount.Common.Google;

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
