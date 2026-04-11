using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Commands;

public record ProcessInvoiceCommand(int Year, int Month, InvoiceDetails? Invoice = null, string? RecipientEmail = null, string? RecipientName = null, string? BaseFolderId = null) : IRequest<ProcessInvoiceResult>;

public class ProcessInvoiceCommandHandler(
    ILogger<ProcessInvoiceCommandHandler> logger,
    IFileGenerator fileGenerator,
    IEmailService emailService,
    IGoogleDriveService cloudStorageService,
    IInvoiceDataProvider invoiceDataProvider,
    IOptions<InvoicesOptions> options) : IRequestHandler<ProcessInvoiceCommand, ProcessInvoiceResult>
{
    public async Task<ProcessInvoiceResult> Handle(ProcessInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (command.Year <= 0) throw new InvalidOperationException("Missing required field: year");
        if (command.Month is <= 0 or > 12) throw new InvalidOperationException("Missing required field: month");

        var baseFolderId = command.BaseFolderId ?? options.Value.BaseFolderId;

        var invoiceExists = await cloudStorageService.InvoiceFileExistsAsync(command.Year, command.Month, baseFolderId);
        if (invoiceExists)
        {
            logger.LogInformation("Invoice has already been processed for this month.");
            return new ProcessInvoiceResult.AlreadyProcessed();
        }

        var recipient = new EmailRecipient
        {
            Email = command.RecipientEmail ?? options.Value.RecipientEmail,
            Name = command.RecipientName ?? options.Value.RecipientName
        };

        if (command.Invoice == null)
        {
            var timeLogReady = await invoiceDataProvider.IsTimeLogReady(command.Year, command.Month);
            if (!timeLogReady)
            {
                logger.LogInformation("Invoice data is not ready yet. Sending reminder...");
                var reminderSent = await SendInvoiceReminderAsync(recipient, command.Year, command.Month);

                return reminderSent
                    ? new ProcessInvoiceResult.ReminderSent(recipient.Email)
                    : new ProcessInvoiceResult.ReminderFailed("Failed to send reminder email");
            }

            var invoiceData = await invoiceDataProvider.GetInvoiceDataAsync(command.Year, command.Month, options.Value.PurchaseNumber);
            return await GenerateAndDeliverAsync(invoiceData, recipient, baseFolderId);
        }

        return await GenerateAndDeliverAsync(command.Invoice.ToModel(command.Year, command.Month), recipient, baseFolderId);
    }

    private async Task<bool> SendInvoiceReminderAsync(EmailRecipient recipient, int year, int month)
    {
        try
        {
            logger.LogInformation("Sending reminder email to {Email} for {Month}/{Year}", recipient.Email, month, year);
            var result = await emailService.SendInvoiceReminderEmailAsync(recipient.Email, recipient.Name, year, month);

            if (result)
                logger.LogInformation("Reminder email sent successfully to {Email}", recipient.Email);
            else
                logger.LogError("Failed to send reminder email to {Email}", recipient.Email);

            return result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending reminder email to {Email}", recipient.Email);
            return false;
        }
    }

    private async Task<ProcessInvoiceResult> GenerateAndDeliverAsync(InvoiceData invoiceModel, EmailRecipient recipient, string baseFolderId)
    {
        logger.LogInformation("Processing invoice {InvoiceNumber} - sending email and uploading to Google Drive", invoiceModel.InvoiceNumber);

        try
        {
            var pdfBytes = await fileGenerator.GenerateInvoicePdfAsync(invoiceModel);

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
