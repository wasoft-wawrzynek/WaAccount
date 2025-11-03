namespace WaAccount.Invoices.Services.Google.Sheet;

public interface IGoogleSheetService
{
    /// <summary>
    /// Gets value from a specified cell in a specified sheet.
    /// </summary>
    /// <param name="sheetName">Sheet name (e.g., "Sheet1")</param>
    /// <param name="cellReference">Cell reference (e.g., "A1", "B5")</param>
    /// <returns>Cell value as string, or null if cell is empty</returns>
    Task<string?> GetCellValueAsync(string sheetName, string cellReference);

    /// <summary>
    /// Gets values from a specified range of cells in a specified sheet.
    /// </summary>
    /// <param name="sheetName">Sheet name (e.g., "Sheet1")</param>
    /// <param name="range">Cell range (e.g., "A1:B5")</param>
    /// <returns>Two-dimensional list of values from the range</returns>
    Task<IList<IList<object>>?> GetRangeValuesAsync(string sheetName, string range);

    /// <summary>
    /// Gets value from a specified cell using A1 notation (e.g., "Sheet1!A1").
    /// </summary>
    /// <param name="a1Notation">Full A1 notation containing sheet name and cell reference (e.g., "Sheet1!A1")</param>
    /// <returns>Cell value as string, or null if cell is empty</returns>
    Task<string?> GetCellValueByA1NotationAsync(string a1Notation);
}
