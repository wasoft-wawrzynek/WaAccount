using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Commands;

public record ProcessInvoiceCommand(int Year, int Month, DateTime? InvoiceDate = null, DateTime? SaleDate = null) : IRequest<ProcessInvoiceResult>;

public class ProcessInvoiceCommandHandler(
    ILogger<ProcessInvoiceCommandHandler> logger,
    IInvoiceDeliveryService invoiceDeliveryService,
    IEmailService emailService,
    IGoogleDriveService cloudStorageService,
    IInvoiceDataProvider invoiceDataProvider,
    IOptions<InvoicesOptions> options) : IRequestHandler<ProcessInvoiceCommand, ProcessInvoiceResult>
{
    public async Task<ProcessInvoiceResult> Handle(ProcessInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (command.Year <= 0) throw new InvalidOperationException("Missing required field: year");
        if (command.Month is <= 0 or > 12) throw new InvalidOperationException("Missing required field: month");

        var baseFolderId = options.Value.BaseFolderId;

        var existingFileUrl = await cloudStorageService.GetInvoiceFileUrlAsync(command.Year, command.Month, baseFolderId);
        if (existingFileUrl is not null)
        {
            logger.LogInformation("Invoice has already been processed for this month.");
            return new ProcessInvoiceResult.AlreadyProcessed();
        }

        var recipient = new EmailRecipient
        {
            Email = options.Value.RecipientEmail,
            Name = options.Value.RecipientName
        };

        var timeLogReady = await invoiceDataProvider.IsTimeLogReady(command.Year, command.Month);
        if (!timeLogReady)
        {
            logger.LogInformation("Invoice data is not ready yet. Sending reminder...");
            var reminderSent = await SendInvoiceReminderAsync(recipient, command.Year, command.Month);

            return reminderSent
                ? new ProcessInvoiceResult.ReminderSent(recipient.Email)
                : new ProcessInvoiceResult.ReminderFailed("Failed to send reminder email");
        }

        var invoiceData = await invoiceDataProvider.GetInvoiceDataAsync(command.Year, command.Month, options.Value.PurchaseNumber, command.InvoiceDate, command.SaleDate);
        return await invoiceDeliveryService.DeliverInvoiceAsync(invoiceData, recipient, baseFolderId);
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
}
