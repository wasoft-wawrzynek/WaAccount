namespace WaAccount.Invoices.Configuration;

public class ResendSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public Guid InvoiceTemplateId { get; set; }
    public Guid ReminderTemplateId { get; set; }
    public string FromEmail { get; set; } = string.Empty;
    /// <summary>Sender name of the emails; also printed on the invoice as the signatory.</summary>
    public string FromName { get; set; } = string.Empty;
}