using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using WaAccount.Common.Extensions;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Validation;

namespace WaAccount.Invoices.Functions;

public class InvoicesFunctions(ILogger<InvoicesFunctions> logger, IInvoiceService invoiceService)
{
    [Function("Invoices_DownloadInvoice")]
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

    [Function("Invoices_ProcessInvoice")]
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
}
