namespace WaAccount.Invoices.Configuration;

public class GoogleSheetSettings : GoogleApiSettings
{
    public string SpreadsheetId { get; set; } = string.Empty;
}
