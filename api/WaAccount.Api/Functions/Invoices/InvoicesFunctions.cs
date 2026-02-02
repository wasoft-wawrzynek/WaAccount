using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using WaAccount.Api.Extensions;
using WaAccount.Api.Helpers;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Validation;

namespace WaAccount.Api.Functions.Invoices;

public class InvoicesFunctions(ILogger<InvoicesFunctions> logger, IInvoiceService invoiceService)
{
    [Function("DownloadInvoice")]
    public async Task<IActionResult> DownloadInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/download")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(DownloadInvoice));

        try
        {
            var input = await request.ToDto<DownloadInvoiceRequest>();
            var errors = InvoiceRequestValidator.Validate(input!);
            if (errors.Count > 0)
            {
                return new BadRequestObjectResult(new { message = "Validation failed.", errors });
            }

            var invoiceModel = input!.Invoice!.ToModel(input.Year, input.Month);
            var pdfBytes = await invoiceService.GenerateInvoicePdfAsync(invoiceModel);

            return new FileContentResult(pdfBytes, "application/pdf") { FileDownloadName = invoiceModel.FileName };
        }
        catch (JsonException jsonEx)
        {
            logger.LogWarning(jsonEx, "Invalid request payload for DownloadInvoice");
            return new BadRequestObjectResult(new { message = "Invalid request payload.", detail = jsonEx.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating invoice PDF");
            return new ObjectResult(new { message = "Internal server error occurred while generating invoice" }) { StatusCode = 500 };
        }
    }

    [Function("ProcessInvoice")]
    public async Task<IActionResult> ProcessInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/process")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(ProcessInvoice));

        try
        {
            var invoiceRequest = await request.ToDto<ProcessInvoiceRequest>();
            var errors = InvoiceRequestValidator.Validate(invoiceRequest!);
            if (errors.Count > 0)
            {
                return new BadRequestObjectResult(new { message = "Validation failed.", errors });
            }

            var result = invoiceRequest == null 
                ? await invoiceService.ProcessInvoiceAsync() 
                : await invoiceService.ProcessInvoiceAsync(invoiceRequest);
            return result.ToActionResult();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing invoice process request");
            return new ObjectResult(new { message = "Internal server error occurred while processing invoice" }) { StatusCode = 500 };
        }
    }

    [Function("ProcessInvoiceScheduled")]
    public async Task<IActionResult> ProcessInvoiceScheduled([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/process-scheduled")] HttpRequest request)
    {
        // TODO: Either remove this function or figure out a way to trigger it on a schedule (Timer Trigger is not allowed for SWA Auth protected functions)
                
        if (!GetScheduledDates().Contains(DateOnly.FromDateTime(DateTime.Now.Date)))
        {
            return new OkObjectResult(new { message = "Not a scheduled processing date." });
        }

        logger.LogInformation("Scheduled invoice generation triggered...");

        try
        {
            var result = await invoiceService.ProcessInvoiceAsync();
            if (result.IsSuccess)
            {
                logger.LogInformation("Scheduled invoice processed successfully.");
            }
            else
            {
                logger.LogError("Scheduled invoice processing failed.");
            }
            return result.ToActionResult();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing scheduled invoice");
            return new ObjectResult(new { message = "Internal server error occurred while processing scheduled invoice" }) { StatusCode = 500 };
        }
    }

    private static IEnumerable<DateOnly> GetScheduledDates()
    {
        var lastBusinessDay = DateTimeHelpers.GetLastBusinessDayOfMonth(DateTime.UtcNow.Year, DateTime.UtcNow.Month);
        return [lastBusinessDay.AddDays(-3), lastBusinessDay.AddDays(-1), lastBusinessDay];
    }
}
