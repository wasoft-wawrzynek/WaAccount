using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Api.Helpers;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Models;
using WaAccount.Invoices.Services;

namespace WaAccount.Api.Functions.Invoices;

public class InvoicesFunctions(ILogger<InvoicesFunctions> logger, IInvoiceService invoiceService)
{
    [Function("DownloadInvoice")]
    public async Task<IActionResult> DownloadInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/download")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(DownloadInvoice));

        try
        {
            var input = await request.ReadFromJsonAsync<InvoiceDetails>();
            if (input == null)
            {
                return new BadRequestObjectResult("Invalid request payload.");
            }

            var invoiceModel = input.ToModel();
            var pdfBytes = await invoiceService.GenerateInvoicePdfAsync(invoiceModel);

            return new FileContentResult(pdfBytes, "application/pdf") { FileDownloadName = invoiceModel.FileName };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating invoice PDF");
            return new ObjectResult(new { message = "Internal server error occurred while generating invoice" }) { StatusCode = 500 };
        }
    }

    [Function("ProcessInvoice")]
    public async Task<IActionResult> ProcessInvoice([HttpTrigger(AuthorizationLevel.Function, "post", Route = "invoices/process")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(ProcessInvoice));

        try
        {
            var result = await invoiceService.ProcessInvoiceAsync();
            if (!result.Success)
            {
                return new ObjectResult(new { message = result.ErrorMessage ?? "Failed to send invoice email" }) { StatusCode = 500 };
            }

            return new OkObjectResult(new
            {
                message = "Invoice processed successfully",
                fileUrl = result.DriveFileUrl
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing invoice process request");
            return new ObjectResult(new { message = "Internal server error occurred while processing invoice" }) { StatusCode = 500 };
        }
    }

    [Function("ProcessInvoiceScheduled")]
    public async Task ProcessInvoiceScheduled([TimerTrigger("0 0 9 23-31 * *")] TimerInfo timerInfo)
    {
        if (!GetScheduledDates().Contains(DateOnly.FromDateTime(DateTime.Now.Date)))
        {
            return;
        }

        logger.LogInformation("Scheduled invoice generation triggered...");

        try
        {
            var result = await invoiceService.ProcessInvoiceAsync();
            if (!result.Success)
            {
                logger.LogError("Failed to process scheduled invoice: {ErrorMessage}", result.ErrorMessage);
            }
            else
            {
                logger.LogInformation("Scheduled invoice processed successfully. File URL: {FileUrl}", result.DriveFileUrl);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing scheduled invoice");
        }
    }

    private static IEnumerable<DateOnly> GetScheduledDates()
    {
        var lastBusinessDay = DateTimeHelpers.GetLastBusinessDayOfMonth(DateTime.UtcNow.Year, DateTime.UtcNow.Month);
        return [lastBusinessDay.AddDays(-3), lastBusinessDay.AddDays(-1), lastBusinessDay];
    }
}
