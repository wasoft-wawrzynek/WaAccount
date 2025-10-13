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

            var content = await request.ReadFromJsonAsync<InvoiceData>();

            var fileContent = await fileGenerator.GenerateInvoiceAsync(content.ToModel());
            return new OkObjectResult(fileContent);
        }
    }
}
