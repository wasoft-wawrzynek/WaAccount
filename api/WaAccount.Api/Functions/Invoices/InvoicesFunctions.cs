using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;

namespace WaAccount.Api.Functions.Invoices
{
    public class InvoicesFunctions(ILogger<InvoicesFunctions> logger, IInvoiceService invoiceService)
    {
        [Function("DownloadInvoice")]
        public async Task<IActionResult> DownloadInvoice([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices/download")] HttpRequest request)
        {
            logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(DownloadInvoice));

            try
            {
                var input = await request.ReadFromJsonAsync<InvoiceData>();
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

        [Function("SendInvoice")]
        public async Task<IActionResult> SendInvoice([HttpTrigger(AuthorizationLevel.Function, "post", Route = "invoices/send")] HttpRequest request)
        {
            logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(SendInvoice));

            try
            {
                var requestBody = await new StreamReader(request.Body).ReadToEndAsync();
                var invoiceRequest = JsonSerializer.Deserialize<SendInvoiceRequest>(requestBody, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                if (invoiceRequest?.InvoiceData == null)
                {
                    return new BadRequestObjectResult("Invalid invoice data provided.");
                }

                var invoiceModel = invoiceRequest.InvoiceData.ToModel();
                var result = await invoiceService.SendInvoiceByInputAsync(invoiceModel, invoiceRequest.RecipientEmail, invoiceRequest.RecipientName);

                if (!result.Success)
                {
                    return new ObjectResult(new { message = result.ErrorMessage ?? "Failed to send invoice email" }) { StatusCode = 500 };
                }

                return new OkObjectResult(new
                {
                    message = "Invoice sent successfully",
                    recipientEmail = invoiceRequest.RecipientEmail,
                    invoiceNumber = invoiceModel.InvoiceNumber,
                    fileUrl = result.DriveFileUrl
                });
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Invalid JSON in request body");
                return new BadRequestObjectResult("Invalid JSON format in request body.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing invoice send request");
                return new ObjectResult(new { message = "Internal server error occurred while sending invoice" }) { StatusCode = 500 };
            }
        }

        [Function("ProcessInvoice")]
        public async Task<IActionResult> ProcessInvoice([HttpTrigger(AuthorizationLevel.Function, "post", Route = "invoices/process")] HttpRequest request)
        {
            logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(ProcessInvoice));

            try
            {
                var result = await invoiceService.SendInvoiceByTimeLogAsync();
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
    }
}
