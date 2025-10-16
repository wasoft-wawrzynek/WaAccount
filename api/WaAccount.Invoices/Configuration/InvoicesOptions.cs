namespace WaAccount.Invoices.Configuration;

public class InvoicesOptions
{
    public const string SectionName = "Invoices";

    public SendGridSettings SendGrid { get; set; } = new();
}

public class SendGridSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string TemplateId { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
}