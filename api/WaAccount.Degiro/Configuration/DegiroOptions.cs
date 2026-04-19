namespace WaAccount.Degiro.Configuration;

public class DegiroOptions
{
	public const string SectionName = "Degiro";
	public required string ConnectionString { get; set; }
	public required string BaseFolderId { get; set; }
	public required string PitExportPathFormat { get; set; }
}
