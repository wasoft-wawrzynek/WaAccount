namespace WaAccount.Invoices.Configuration;

public class InvoicesOptions
{
    public const string SectionName = "Invoices";

    public SendGridSettings SendGrid { get; set; } = new();
    public GoogleDriveSettings GoogleDrive { get; set; } = new();
    public GoogleSheetSettings GoogleSheet { get; set; } = new();
}
