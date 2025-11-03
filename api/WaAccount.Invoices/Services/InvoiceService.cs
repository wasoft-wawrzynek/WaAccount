using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Models;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Services;

public interface IInvoiceService
{
    /// <summary>
    /// Generate PDF invoice and return as byte array
    /// </summary>
    Task<byte[]> GenerateInvoicePdfAsync(InvoiceData invoiceData);

    /// <summary>
    /// Processes the invoice (generate PDF, send email, upload to Google Drive) based on client input.
    /// For email recipient and Google Drive folder, uses provided values or defaults from configuration.
    /// </summary>
    /// <returns></returns>
    Task<ProcessInvoiceResult> ProcessInvoiceAsync(ProcessInvoiceRequest request);

    /// <summary>
    /// Processes the invoice (generate PDF, send email, upload to Google Drive) based on current date and configuration.
    /// </summary>
    /// <returns></returns>
    Task<ProcessInvoiceResult> ProcessInvoiceAsync();
}

public class InvoiceService(ILogger<InvoiceService> logger, IFileGenerator fileGenerator, IEmailService emailService, IGoogleDriveService cloudStorageService, IInvoiceDataProvider invoiceDataProvider, IOptions<InvoicesOptions> options) : IInvoiceService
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

    public async Task<ProcessInvoiceResult> ProcessInvoiceAsync(ProcessInvoiceRequest request)
    {
        var baseFolderId = request.BaseFolderId ?? options.Value.GoogleApi.Drive.BaseFolderId;

        var invoiceExists = await cloudStorageService.InvoiceFileExistsAsync(request.Year, request.Month, baseFolderId);
        if (invoiceExists)
        {
            logger.LogInformation("Invoice has already been processed for this month.");
            return new ProcessInvoiceResult.AlreadyProcessed();
        }

        var recipient = new EmailRecipient
        {
            Email = request.RecipientEmail ?? options.Value.Default.RecipientEmail,
            Name = request.RecipientName ?? options.Value.Default.RecipientName
        };

        if (request.Invoice == null)
        {
            var timeLogReady = await invoiceDataProvider.IsTimeLogReady(request.Year, request.Month);
            if (!timeLogReady)
            {
                logger.LogInformation("Invoice data is not ready yet. Sending reminder...");
                var reminderSent = await SendInvoiceReminderAsync(recipient, request.Year, request.Month);

                return reminderSent
                    ? new ProcessInvoiceResult.ReminderSent(recipient.Email)
                    : new ProcessInvoiceResult.ReminderFailed("Failed to send reminder email");
            }

            var invoiceData = await invoiceDataProvider.GetInvoiceDataAsync(request.Year, request.Month, options.Value.Default.PurchaseNumber);
            return await ProcessInvoiceAsync(invoiceData, recipient, baseFolderId);
        }

        return await ProcessInvoiceAsync(request.Invoice.ToModel(request.Year, request.Month), recipient, baseFolderId);
    }

    public async Task<ProcessInvoiceResult> ProcessInvoiceAsync()
    {
        var now = DateTime.UtcNow;
        var baseFolderId = options.Value.GoogleApi.Drive.BaseFolderId;
        var recipient = new EmailRecipient { Email = options.Value.Default.RecipientEmail, Name = options.Value.Default.RecipientName };

        var invoiceExists = await cloudStorageService.InvoiceFileExistsAsync(now.Year, now.Month, baseFolderId);
        if (invoiceExists)
        {
            logger.LogInformation("Invoice has already been processed for this month.");
            return new ProcessInvoiceResult.AlreadyProcessed();
        }

        var timeLogReady = await invoiceDataProvider.IsTimeLogReady(now.Year, now.Month);
        if (!timeLogReady)
        {
            logger.LogInformation("Invoice data is not ready yet. Sending reminder...");
            var reminderSent = await SendInvoiceReminderAsync(recipient, now.Year, now.Month);

            return reminderSent
                ? new ProcessInvoiceResult.ReminderSent(recipient.Email)
                : new ProcessInvoiceResult.ReminderFailed("Failed to send reminder email");
        }

        var invoiceData = await invoiceDataProvider.GetInvoiceDataAsync(now.Year, now.Month, options.Value.Default.PurchaseNumber);
        return await ProcessInvoiceAsync(invoiceData, recipient, baseFolderId);
    }

    private async Task<bool> SendInvoiceReminderAsync(EmailRecipient recipient, int year, int month)
    {
        try
        {
            logger.LogInformation("Sending reminder email to {Email} for {Month}/{Year}", recipient.Email, month, year);
            var result = await emailService.SendInvoiceReminderEmailAsync(recipient.Email, recipient.Name, year, month);
            
            if (result)
            {
                logger.LogInformation("Reminder email sent successfully to {Email}", recipient.Email);
            }
            else
            {
                logger.LogError("Failed to send reminder email to {Email}", recipient.Email);
            }
            
            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending reminder email to {Email}", recipient.Email);
            return false;
        }
    }

    private async Task<ProcessInvoiceResult> ProcessInvoiceAsync(InvoiceData invoiceModel, EmailRecipient recipient, string baseFolderId)
    {
        logger.LogInformation("Processing invoice {InvoiceNumber} - sending email and uploading to Google Drive", invoiceModel.InvoiceNumber);

        try
        {
            var pdfBytes = await GenerateInvoicePdfAsync(invoiceModel);

            var driveResult = await cloudStorageService.UploadInvoiceAsync(pdfBytes, invoiceModel, baseFolderId);
            if (!driveResult.Success)
            {
                logger.LogError("Failed to upload invoice {InvoiceNumber} to Google Drive: {Error}", invoiceModel.InvoiceNumber, driveResult.ErrorMessage);
                return new ProcessInvoiceResult.UploadFailed(driveResult.ErrorMessage ?? "Unknown error");
            }

            var emailResult = await emailService.SendInvoiceEmailAsync(recipient.Email, recipient.Name, invoiceModel, pdfBytes);
            if (!emailResult)
            {
                logger.LogError("Failed to send invoice {InvoiceNumber} to {Email}", invoiceModel.InvoiceNumber, recipient.Email);
                return new ProcessInvoiceResult.EmailFailed(recipient.Email, driveResult.FileUrl ?? string.Empty, "Failed to send invoice email");
            }

            logger.LogInformation("Invoice {InvoiceNumber} processed successfully - email sent to {Email} and uploaded to Google Drive", invoiceModel.InvoiceNumber, recipient.Email);
            return new ProcessInvoiceResult.Success(driveResult.FileUrl ?? string.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing invoice {InvoiceNumber}", invoiceModel.InvoiceNumber);
            return new ProcessInvoiceResult.ProcessingError(ex.Message);
        }
    }
}
