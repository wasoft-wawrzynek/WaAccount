namespace WaAccount.Invoices.Configuration;

public class ResendSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public Guid InvoiceTemplateId { get; set; }
    public Guid ReminderTemplateId { get; set; }
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
}