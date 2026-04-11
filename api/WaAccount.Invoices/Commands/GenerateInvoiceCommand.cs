using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Dto;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Google.Drive;

namespace WaAccount.Invoices.Commands;

public record GenerateInvoiceCommand(int Year, int Month, InvoiceDetails Invoice, string? RecipientEmail = null, string? RecipientName = null, string? BaseFolderId = null) : IRequest<ProcessInvoiceResult>;

public class GenerateInvoiceCommandHandler(
    ILogger<GenerateInvoiceCommandHandler> logger,
    IInvoiceDeliveryService invoiceDeliveryService,
    IGoogleDriveService cloudStorageService,
    IOptions<InvoicesOptions> options) : IRequestHandler<GenerateInvoiceCommand, ProcessInvoiceResult>
{
    public async Task<ProcessInvoiceResult> Handle(GenerateInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (command.Year <= 0) throw new InvalidOperationException("Missing required field: year");
        if (command.Month is <= 0 or > 12) throw new InvalidOperationException("Missing required field: month");

        var baseFolderId = command.BaseFolderId ?? options.Value.BaseFolderId;

        var existingFileUrl = await cloudStorageService.GetInvoiceFileUrlAsync(command.Year, command.Month, baseFolderId);
        if (existingFileUrl is not null)
        {
            logger.LogInformation("Invoice has already been processed for this month.");
            return new ProcessInvoiceResult.AlreadyProcessed();
        }

        var recipient = new EmailRecipient
        {
            Email = command.RecipientEmail ?? options.Value.RecipientEmail,
            Name = command.RecipientName ?? options.Value.RecipientName
        };

        return await invoiceDeliveryService.DeliverInvoiceAsync(command.Invoice.ToModel(command.Year, command.Month), recipient, baseFolderId);
    }
}
