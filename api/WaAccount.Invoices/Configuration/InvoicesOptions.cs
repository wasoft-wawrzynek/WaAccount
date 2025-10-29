namespace WaAccount.Invoices.Configuration;

public class InvoicesOptions
{
    public const string SectionName = "Invoices";

    public required SendGridSettings SendGrid { get; set; }
    public required GoogleApiSettings GoogleApi { get; set; }
    public required DefaultInvoiceSettings Default { get; set; }
}
