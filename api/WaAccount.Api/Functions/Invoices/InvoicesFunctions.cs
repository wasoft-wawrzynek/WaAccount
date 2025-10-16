using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using WaAccount.Invoices.Contract;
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
                // Read and validate input
                var input = await request.ReadFromJsonAsync<InvoiceData>();
                if (input == null)
                {
                    return new BadRequestObjectResult("Invalid request payload.");
                }

                // Delegate to invoice service
                var pdfBytes = await invoiceService.GenerateInvoicePdfAsync(input);

                // Return PDF response
                return new FileContentResult(pdfBytes, "application/pdf")
                {
                    FileDownloadName = $"Faktura_1_{input.Month}_{input.Year}.pdf"
                };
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
                // Read and deserialize request
                var requestBody = await new StreamReader(request.Body).ReadToEndAsync();
                var invoiceRequest = JsonSerializer.Deserialize<SendInvoiceRequest>(requestBody, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                if (invoiceRequest?.InvoiceData == null)
                {
                    return new BadRequestObjectResult("Invalid invoice data provided.");
                }

                // Delegate to invoice service
                var result = await invoiceService.SendInvoiceAsync(
                    invoiceRequest.InvoiceData,
                    invoiceRequest.RecipientEmail,
                    invoiceRequest.RecipientName);

                // Return result
                if (!result.Success)
                {
                    return new ObjectResult(new { message = result.ErrorMessage ?? "Failed to send invoice email" }) { StatusCode = 500 };
                }

                return new OkObjectResult(new
                {
                    message = "Invoice sent successfully",
                    recipientEmail = result.RecipientEmail,
                    invoiceNumber = result.InvoiceNumber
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
    }

    public class SendInvoiceRequest
    {
        public InvoiceData InvoiceData { get; set; } = null!;
        public string? RecipientEmail { get; set; }
        public string? RecipientName { get; set; }
    }
}
