using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;

namespace WaAccount.Invoices.Services;

public interface IInvoiceService
{
    /// <summary>
    /// Generate PDF invoice and return as byte array
    /// </summary>
    Task<byte[]> GenerateInvoicePdfAsync(InvoiceData invoiceData);

    /// <summary>
    /// Generate and send invoice via email
    /// </summary>
    Task<SendInvoiceResult> SendInvoiceAsync(InvoiceData invoiceData, string recipientEmail, string recipientName);
}

public class InvoiceService(IFileGenerator fileGenerator, IEmailService emailService, ILogger<InvoiceService> logger) : IInvoiceService
{
    public async Task<byte[]> GenerateInvoicePdfAsync(InvoiceData invoiceData)
    {
        logger.LogInformation("Generating PDF for invoice {InvoiceNumber}", $"1/{invoiceData.Month}/{invoiceData.Year}");

        try
        {
            var invoiceModel = invoiceData.ToModel();
            return await fileGenerator.GenerateInvoicePdfAsync(invoiceModel);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating PDF for invoice {InvoiceNumber}", $"1/{invoiceData.Month}/{invoiceData.Year}");
            throw;
        }
    }

    public async Task<SendInvoiceResult> SendInvoiceAsync(InvoiceData invoiceData, string recipientEmail, string recipientName)
    {
        var invoiceNumber = $"1/{invoiceData.Month}/{invoiceData.Year}";
        logger.LogInformation("Sending invoice {InvoiceNumber} via email", invoiceNumber);

        try
        {
            // Generate PDF
            var pdfBytes = await GenerateInvoicePdfAsync(invoiceData);

            if (string.IsNullOrEmpty(recipientEmail))
            {
                return SendInvoiceResult.CreateFailure("No recipient email provided and no default email configured", null, invoiceNumber);
            }

            // Convert to internal model for email service
            var invoiceModel = invoiceData.ToModel();

            // Send email
            var emailSent = await emailService.SendInvoiceEmailAsync(recipientEmail, recipientName, invoiceModel, pdfBytes);

            if (!emailSent)
            {
                logger.LogError("Failed to send invoice {InvoiceNumber} to {Email}", invoiceNumber, recipientEmail);

                return SendInvoiceResult.CreateFailure("Failed to send email", recipientEmail, invoiceNumber);
            }

            logger.LogInformation("Invoice {InvoiceNumber} sent successfully to {Email}", invoiceNumber, recipientEmail);
            return SendInvoiceResult.CreateSuccess(recipientEmail, invoiceNumber);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending invoice {InvoiceNumber}", invoiceNumber);
            return SendInvoiceResult.CreateFailure(ex.Message, null, invoiceNumber);
        }
    }
}