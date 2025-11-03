using Google.Apis.Sheets.v4;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;

namespace WaAccount.Invoices.Services.Google.Sheet;

public class GoogleSheetService : IGoogleSheetService, IDisposable
{
    private readonly ILogger<GoogleSheetService> _logger;
    private readonly GoogleSheetSettings _settings;
    private readonly Lazy<SheetsService> _sheetsService;

    public GoogleSheetService(ILogger<GoogleSheetService> logger, IGoogleServiceFactory googleServiceFactory, IOptions<InvoicesOptions> options)
    {
        _settings = options.Value.GoogleApi.Sheet;
        _logger = logger;
        _sheetsService = new Lazy<SheetsService>(googleServiceFactory.CreateSheetsService);

        if (string.IsNullOrEmpty(_settings.SpreadsheetId))
        {
            throw new InvalidOperationException("SpreadsheetId is required in GoogleSheet configuration.");
        }
    }

    public async Task<string?> GetCellValueAsync(string sheetName, string cellReference)
    {
        if (string.IsNullOrWhiteSpace(sheetName))
        {
            throw new ArgumentException("Sheet name cannot be null or empty.", nameof(sheetName));
        }

        if (string.IsNullOrWhiteSpace(cellReference))
        {
            throw new ArgumentException("Cell reference cannot be null or empty.", nameof(cellReference));
        }

        var range = $"{sheetName}!{cellReference}";
        return await GetCellValueByA1NotationAsync(range);
    }

    public async Task<IList<IList<object>>?> GetRangeValuesAsync(string sheetName, string range)
    {
        if (string.IsNullOrWhiteSpace(sheetName))
        {
            throw new ArgumentException("Sheet name cannot be null or empty.", nameof(sheetName));
        }

        if (string.IsNullOrWhiteSpace(range))
        {
            throw new ArgumentException("Range cannot be null or empty.", nameof(range));
        }

        var fullRange = $"{sheetName}!{range}";

        try
        {
            _logger.LogInformation("Fetching range values from spreadsheet {SpreadsheetId}, range: {Range}", 
                _settings.SpreadsheetId, fullRange);

            var request = _sheetsService.Value.Spreadsheets.Values.Get(_settings.SpreadsheetId, fullRange);
            var response = await request.ExecuteAsync();

            if (response?.Values == null || response.Values.Count == 0)
            {
                _logger.LogWarning("No data found in range {Range}", fullRange);
                return null;
            }

            _logger.LogInformation("Successfully fetched {RowCount} rows from range {Range}", 
                response.Values.Count, fullRange);

            return response.Values;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching range values from spreadsheet {SpreadsheetId}, range: {Range}", 
                _settings.SpreadsheetId, fullRange);
            throw;
        }
    }

    public async Task<string?> GetCellValueByA1NotationAsync(string a1Notation)
    {
        if (string.IsNullOrWhiteSpace(a1Notation))
        {
            throw new ArgumentException("A1 notation cannot be null or empty.", nameof(a1Notation));
        }

        try
        {
            _logger.LogInformation("Fetching cell value from spreadsheet {SpreadsheetId}, cell: {Cell}", 
                _settings.SpreadsheetId, a1Notation);

            var request = _sheetsService.Value.Spreadsheets.Values.Get(_settings.SpreadsheetId, a1Notation);
            var response = await request.ExecuteAsync();

            if (response?.Values == null || response.Values.Count == 0)
            {
                _logger.LogWarning("No data found in cell {Cell}", a1Notation);
                return null;
            }

            var firstRow = response.Values[0];
            if (firstRow == null || firstRow.Count == 0)
            {
                _logger.LogWarning("Cell {Cell} is empty", a1Notation);
                return null;
            }

            var value = firstRow[0]?.ToString();
            _logger.LogInformation("Successfully fetched value from cell {Cell}: {Value}", a1Notation, value);

            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching cell value from spreadsheet {SpreadsheetId}, cell: {Cell}", 
                _settings.SpreadsheetId, a1Notation);
            throw;
        }
    }

    public void Dispose()
    {
        if (_sheetsService.IsValueCreated)
        {
            _sheetsService.Value.Dispose();
        }
    }
}
