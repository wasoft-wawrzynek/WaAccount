namespace WaAccount.Invoices.Configuration;

public class SendGridSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string InvoiceTemplateId { get; set; } = string.Empty;
    public string ReminderTemplateId { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
}