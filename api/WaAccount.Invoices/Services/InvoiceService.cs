using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Models;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Storage;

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
    Task<SendInvoiceResult> SendInvoiceByInputAsync(InvoiceData invoiceData, string recipientEmail, string recipientName);

    Task<SendInvoiceResult> SendInvoiceByTimeLogAsync();
}

public class InvoiceService(ILogger<InvoiceService> logger, IFileGenerator fileGenerator, IEmailService emailService, ICloudStorageService cloudStorageService, IInvoiceDataProvider invoiceDataProvider) : IInvoiceService
{
    public async Task<byte[]> GenerateInvoicePdfAsync(InvoiceData invoiceModel)
    {
        logger.LogInformation("Generating PDF for invoice {InvoiceNumber}", invoiceModel.InvoiceNumber);

        try
        {
            return await fileGenerator.GenerateInvoicePdfAsync(invoiceModel);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating PDF for invoice {InvoiceNumber}", invoiceModel.InvoiceNumber);
            throw;
        }
    }

    public async Task<SendInvoiceResult> SendInvoiceByInputAsync(InvoiceData invoiceData, string recipientEmail, string recipientName) => await SendInvoiceAsync(invoiceData, recipientEmail, recipientName);

    public async Task<SendInvoiceResult> SendInvoiceByTimeLogAsync()
    {
        // TODO: Load it from settings or parameters
        var purchaseNumber = "6430 0000 0507";
        var recipientEmail = "pawel.wawrzynek@gmail.com";
        var recipientName = "Paweł Wawrzynek";

        var invoiceModel = await invoiceDataProvider.GetInvoiceDataAsync(DateTime.UtcNow.Year, DateTime.UtcNow.Month, purchaseNumber);
        return await SendInvoiceAsync(invoiceModel, recipientEmail, recipientName);
    }

    private async Task<SendInvoiceResult> SendInvoiceAsync(InvoiceData invoiceModel, string recipientEmail, string recipientName)
    {
        logger.LogInformation("Processing invoice {InvoiceNumber} - sending email and uploading to Google Drive", invoiceModel.InvoiceNumber);

        try
        {
            var pdfBytes = await GenerateInvoicePdfAsync(invoiceModel);

            var driveUploadTask = cloudStorageService.UploadInvoiceAsync(pdfBytes, invoiceModel);
            var emailTask = emailService.SendInvoiceEmailAsync(recipientEmail, recipientName, invoiceModel, pdfBytes);
            await Task.WhenAll(driveUploadTask, emailTask);

            var driveResult = await driveUploadTask;
            var emailSent = await emailTask;

            var errors = new List<string>();

            if (!emailSent)
            {
                errors.Add("Failed to send email");
                logger.LogError("Failed to send invoice {InvoiceNumber} to {Email}", invoiceModel.InvoiceNumber, recipientEmail);
            }

            if (!driveResult.Success)
            {
                errors.Add($"Failed to upload to Google Drive: {driveResult.ErrorMessage}");
                logger.LogError("Failed to upload invoice {InvoiceNumber} to Google Drive: {Error}", invoiceModel.InvoiceNumber, driveResult.ErrorMessage);
            }

            if (errors.Count > 0)
            {
                return SendInvoiceResult.CreateFailure(string.Join("; ", errors));
            }

            logger.LogInformation("Invoice {InvoiceNumber} processed successfully - email sent to {Email} and uploaded to Google Drive", invoiceModel.InvoiceNumber, recipientEmail);
            return SendInvoiceResult.CreateSuccess(driveResult.FileUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing invoice {InvoiceNumber}", invoiceModel.InvoiceNumber);
            return SendInvoiceResult.CreateFailure(ex.Message);
        }
    }
}
