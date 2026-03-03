namespace WaAccount.Invoices.Configuration;

public class GoogleApiOptions
{
    public const string SectionName = "GoogleApi";
    public string ApplicationName { get; set; } = "WaAccount";
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}