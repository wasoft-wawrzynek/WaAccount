using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Contract;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services;

namespace WaAccount.Api.Functions.Invoices
{
    public class InvoicesFunctions(ILogger<InvoicesFunctions> logger, IFileGenerator fileGenerator)
    {
        [Function("Invoices_GenerateFromRequest")]
        public async Task<IActionResult> GenerateFromRequestAsync([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices")] HttpRequest request)
        {
            logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GenerateFromRequestAsync));

            var input = await request.ReadFromJsonAsync<InvoiceData>();
            if (input == null)
            {
                return new BadRequestObjectResult("Invalid request payload.");
            }

            var tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");

            try
            {
                var success = await fileGenerator.GenerateInvoiceAsync(input.ToModel(), tempFilePath);
                if (!success || !File.Exists(tempFilePath))
                {
                    return new StatusCodeResult(StatusCodes.Status500InternalServerError);
                }

                var fileBytes = await File.ReadAllBytesAsync(tempFilePath);
                return new FileContentResult(fileBytes, "application/pdf")
                {
                    FileDownloadName = $"Faktura_1_{input.Month}_{input.Year}.pdf"
                };
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
        }
    }
}
