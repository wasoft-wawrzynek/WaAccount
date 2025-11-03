using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Globalization;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Models;

namespace WaAccount.Invoices.Services.Email;

public class SendGridEmailService(ISendGridClient sendGridClient, IOptions<InvoicesOptions> options, ILogger<SendGridEmailService> logger) : IEmailService
{
    public async Task<bool> SendInvoiceEmailAsync(string recipientEmail, string recipientName, InvoiceData invoiceData, byte[] invoicePdf)
    {
        try
        {
            var sendGridSettings = options.Value.SendGrid;

            var from = new EmailAddress(sendGridSettings.FromEmail, sendGridSettings.FromName);
            var to = new EmailAddress(recipientEmail, recipientName);
            
            var templateData = new
            {
                month = invoiceData.InvoiceDate.ToString("MMMM", CultureInfo.InvariantCulture),
            };

            var message = MailHelper.CreateSingleTemplateEmail(from, to, sendGridSettings.InvoiceTemplateId, templateData);
            
            message.AddHeader("X-Priority", "1");
            message.AddHeader("Importance", "high");
            message.AddHeader("X-MSMail-Priority", "High");
            
            message.AddCategory("WaAccount");
            message.AddCategory("Invoices");
            
            if (invoicePdf.Length > 0)
            {
                var attachment = new Attachment
                {
                    Content = Convert.ToBase64String(invoicePdf),
                    Type = "application/pdf",
                    Filename = invoiceData.FileName,
                    Disposition = "attachment"
                };
                message.AddAttachment(attachment);
            }

            var response = await sendGridClient.SendEmailAsync(message);

            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Body.ReadAsStringAsync();
                logger.LogError("Failed to send invoice email to {Email}. Status: {Status}, Response: {Response}", recipientEmail, response.StatusCode, responseBody);
                return false;
            }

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
            var sendGridSettings = options.Value.SendGrid;

            var from = new EmailAddress(sendGridSettings.FromEmail, sendGridSettings.FromName);
            var to = new EmailAddress(recipientEmail, recipientName);
            
            var templateData = new
            {
                month = invoiceDate.ToString("MMMM", CultureInfo.InvariantCulture),
            };

            var message = MailHelper.CreateSingleTemplateEmail(from, to, sendGridSettings.ReminderTemplateId, templateData);

            message.AddHeader("X-Priority", "2");
            message.AddHeader("Importance", "normal");
            
            message.AddCategory("WaAccount");
            message.AddCategory("Invoices");
            
            var response = await sendGridClient.SendEmailAsync(message);

            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Body.ReadAsStringAsync();
                logger.LogError("Failed to send reminder email to {Email}. Status: {Status}, Response: {Response}", recipientEmail, response.StatusCode, responseBody);
                return false;
            }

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