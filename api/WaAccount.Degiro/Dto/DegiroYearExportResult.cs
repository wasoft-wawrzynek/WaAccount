namespace WaAccount.Degiro.Dto;

public class DegiroYearExportResult
{
	public int Year { get; set; }
	public string SpreadsheetId { get; set; } = string.Empty;
	public string SpreadsheetName { get; set; } = "Degiro";
	public string SpreadsheetUrl { get; set; } = string.Empty;
	public string FolderId { get; set; } = string.Empty;
	public int SalesCount { get; set; }
	public int DividendsCount { get; set; }
	public int FeesCount { get; set; }
}