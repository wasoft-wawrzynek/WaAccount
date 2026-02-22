namespace WaAccount.Degiro.Configuration;

public class DegiroOptions
{
	public const string SectionName = "Degiro";
	public required GoogleApiSettings GoogleApi { get; set; }
}

public class GoogleApiSettings
{
	public string ApplicationName { get; set; } = "WaAccount Degiro";
	public required GoogleDriveSettings Drive { get; set; }
	public required OAuthSettings OAuth { get; set; }
}

public class GoogleDriveSettings
{
	public string BaseFolderId { get; set; } = string.Empty;
}

public class OAuthSettings
{
	public string ClientId { get; set; } = string.Empty;
	public string ClientSecret { get; set; } = string.Empty;
	public string RefreshToken { get; set; } = string.Empty;
}