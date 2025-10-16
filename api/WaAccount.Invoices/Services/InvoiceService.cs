using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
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
    Task<SendInvoiceResult> SendInvoiceAsync(InvoiceData invoiceData, string recipientEmail, string recipientName);
}

public class InvoiceService(IFileGenerator fileGenerator, IEmailService emailService, ICloudStorageService cloudStorageService, ILogger<InvoiceService> logger) : IInvoiceService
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
        var invoiceModel = invoiceData.ToModel();

        logger.LogInformation("Processing invoice {InvoiceNumber} - sending email and uploading to Google Drive", invoiceModel.InvoiceNumber);

        try
        {
            // Generate PDF
            var pdfBytes = await GenerateInvoicePdfAsync(invoiceData);

            if (string.IsNullOrEmpty(recipientEmail))
            {
                return SendInvoiceResult.CreateFailure("No recipient email provided and no default email configured", null, invoiceModel.InvoiceNumber);
            }

            // Upload to Google Drive with dynamic path: /{year}/{year.month}/Przychód
            var fileName = $"Faktura_{invoiceModel.InvoiceNumber.Replace("/", "_")}.pdf";
            var folderPath = new string[] 
            { 
                invoiceData.Year.ToString(), 
                $"{invoiceData.Year}.{invoiceData.Month:D2}", 
                "Przychód" 
            };
            var driveUploadTask = cloudStorageService.UploadFileWithPathAsync(pdfBytes, fileName, folderPath);

            // Send email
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
                return SendInvoiceResult.CreateFailure(string.Join("; ", errors), recipientEmail, invoiceModel.InvoiceNumber);
            }

            logger.LogInformation("Invoice {InvoiceNumber} processed successfully - email sent to {Email} and uploaded to Google Drive", invoiceModel.InvoiceNumber, recipientEmail);

            return SendInvoiceResult.CreateSuccess(recipientEmail, invoiceModel.InvoiceNumber, driveResult.FileUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing invoice {InvoiceNumber}", invoiceModel.InvoiceNumber);
            return SendInvoiceResult.CreateFailure(ex.Message, null, invoiceModel.InvoiceNumber);
        }
    }
}