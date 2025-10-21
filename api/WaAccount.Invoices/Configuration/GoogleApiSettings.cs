namespace WaAccount.Invoices.Configuration;

/// <summary>
/// Base class for Google API settings (Drive, Sheets, etc.)
/// </summary>
public abstract class GoogleApiSettings
{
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
