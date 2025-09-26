using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Invoices.Contract;

namespace WaAccount.Api.Functions.Invoices
{
    public class InvoicesFunctions(ILogger<InvoicesFunctions> logger)
    {
        [Function("Invoices_GenerateFromRequest")]
        public async Task<IActionResult> GenerateFromRequestAsync([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "invoices")] HttpRequest req)
        {
            logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(GenerateFromRequestAsync));

            var content = await req.ReadFromJsonAsync<InvoiceData>();
            return new OkObjectResult("TODO");
        }
    }
}
