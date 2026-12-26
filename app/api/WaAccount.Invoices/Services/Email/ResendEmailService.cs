using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Resend;
using System.Globalization;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Services.Email;

public interface IEmailService
{
    /// <summary>
    /// Sends the invoice email with the PDF attached. False when sending failed (the error is logged).
    /// </summary>
    Task<bool> SendInvoiceEmailAsync(string recipientEmail, string recipientName, InvoiceData invoiceData, byte[] invoicePdf);

    /// <summary>
    /// Sends a reminder that the time log for the month is not complete yet. False when sending failed (the error is logged).
    /// </summary>
    Task<bool> SendInvoiceReminderEmailAsync(string recipientEmail, string recipientName, int year, int month);
}

public class ResendEmailService(IResend resendClient, IOptions<InvoicesOptions> options, ILogger<ResendEmailService> logger) : IEmailService
{
    public async Task<bool> SendInvoiceEmailAsync(string recipientEmail, string recipientName, InvoiceData invoiceData, byte[] invoicePdf)
    {
        try
        {
            var resendSettings = options.Value.Resend;
            var monthName = invoiceData.InvoiceDate.ToString("MMMM", CultureInfo.InvariantCulture);

            var message = new EmailMessage
            {
                From = new EmailAddress() { DisplayName = resendSettings.FromName, Email = resendSettings.FromEmail },
                Subject = $"KRK B2B Payment - {monthName}",
                To = [new EmailAddress { DisplayName = recipientName, Email = recipientEmail }],
                Template = new EmailMessageTemplate
                {
                    TemplateId = resendSettings.InvoiceTemplateId,
                    Variables = new Dictionary<string, object> { ["month"] = monthName }
                },
                Headers = new Dictionary<string, string>
                {
                    ["X-Priority"] = "1",
                    ["Importance"] = "high",
                    ["X-MSMail-Priority"] = "High"
                },
                Tags = [new EmailTag { Name = "category", Value = "WaAccount" }, new EmailTag { Name = "type", Value = "Invoice" }]
            };

            if (invoicePdf.Length > 0)
            {
                message.Attachments ??= [];
                message.Attachments.Add(new EmailAttachment
                {
                    Filename = invoiceData.FileName,
                    Content = invoicePdf,
                    ContentType = "application/pdf"
                });
            }

            await resendClient.EmailSendAsync(message);

            logger.LogInformation("Invoice email sent successfully to {Email}", recipientEmail);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending invoice email to {Email}", recipientEmail);
            return false;
        }
    }

    public async Task<bool> SendInvoiceReminderEmailAsync(string recipientEmail, string recipientName, int year, int month)
    {
        var invoiceDate = new DateTime(year, month, 1);

        try
        {
            var resendSettings = options.Value.Resend;
            var monthName = invoiceDate.ToString("MMMM", CultureInfo.InvariantCulture);

            var message = new EmailMessage
            {
                From = new EmailAddress() { DisplayName = resendSettings.FromName, Email = resendSettings.FromEmail },
                Subject = $"Time log for {monthName} needs completing",
                To = [new EmailAddress { DisplayName = recipientName, Email = recipientEmail }],
                Template = new EmailMessageTemplate
                {
                    TemplateId = resendSettings.ReminderTemplateId,
                    Variables = new Dictionary<string, object> { ["month"] = monthName }
                },
                Headers = new Dictionary<string, string>
                {
                    ["X-Priority"] = "2",
                    ["Importance"] = "normal"
                },
                Tags = [new EmailTag { Name = "category", Value = "WaAccount" }, new EmailTag { Name = "type", Value = "Reminder" }]
            };

            await resendClient.EmailSendAsync(message);

            logger.LogInformation("Reminder email sent successfully to {Email} for {Month}", recipientEmail, invoiceDate.ToString("MMMM yyyy"));
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending reminder email to {Email}", recipientEmail);
            return false;
        }
    }
}
