using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Services;

public interface IInvoiceDeliveryService
{
    /// <summary>
    /// Generates invoice PDF, uploads it to Google Drive, and sends it via email.
    /// </summary>
    Task<ProcessInvoiceResult> DeliverInvoiceAsync(InvoiceData invoiceData, EmailRecipient recipient, string baseFolderId);
}

public class InvoiceDeliveryService(ILogger<InvoiceDeliveryService> logger, IFileGenerator fileGenerator, IEmailService emailService, IGoogleDriveService cloudStorageService) : IInvoiceDeliveryService
{
    public async Task<ProcessInvoiceResult> DeliverInvoiceAsync(InvoiceData invoiceData, EmailRecipient recipient, string baseFolderId)
    {
        logger.LogInformation("Processing invoice {InvoiceNumber} - sending email and uploading to Google Drive", invoiceData.InvoiceNumber);

        try
        {
            var pdfBytes = await fileGenerator.GenerateInvoicePdfAsync(invoiceData);

            var driveResult = await cloudStorageService.UploadInvoiceAsync(pdfBytes, invoiceData, baseFolderId);
            if (!driveResult.Success)
            {
                logger.LogError("Failed to upload invoice {InvoiceNumber} to Google Drive: {Error}", invoiceData.InvoiceNumber, driveResult.ErrorMessage);
                return new ProcessInvoiceResult.UploadFailed(driveResult.ErrorMessage ?? "Unknown error");
            }

            var emailResult = await emailService.SendInvoiceEmailAsync(recipient.Email, recipient.Name, invoiceData, pdfBytes);
            if (!emailResult)
            {
                logger.LogError("Failed to send invoice {InvoiceNumber} to {Email}", invoiceData.InvoiceNumber, recipient.Email);
                return new ProcessInvoiceResult.EmailFailed(recipient.Email, driveResult.FileUrl ?? string.Empty, "Failed to send invoice email");
            }

            logger.LogInformation("Invoice {InvoiceNumber} processed successfully - email sent to {Email} and uploaded to Google Drive", invoiceData.InvoiceNumber, recipient.Email);
            return new ProcessInvoiceResult.Success(driveResult.FileUrl ?? string.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing invoice {InvoiceNumber}", invoiceData.InvoiceNumber);
            return new ProcessInvoiceResult.ProcessingError(ex.Message);
        }
    }
}
