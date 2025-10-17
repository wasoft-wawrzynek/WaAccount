namespace WaAccount.Invoices.Configuration;

public class GoogleDriveSettings
{
    public string BaseFolderId { get; set; } = string.Empty;
    public string ApplicationName { get; set; } = "WaAccount Invoices";
    public OAuthSettings? OAuth { get; set; }
    public ServiceAccountJsonSettings? ServiceAccountJson { get; set; }
    public ServiceAccountFileSettings? ServiceAccountFile { get; set; }
}

public class OAuthSettings
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}

public class ServiceAccountJsonSettings
{
    public string KeyJson { get; set; } = string.Empty;
}

public class ServiceAccountFileSettings
{
    public string KeyPath { get; set; } = string.Empty;
}