namespace WaAccount.Degiro.Dto;

public class DegiroYearExcelExportFile
{
	public required byte[] Content { get; init; }
	public required string FileName { get; init; }
	public required string ContentType { get; init; }
}
