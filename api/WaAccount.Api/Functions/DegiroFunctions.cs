using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Api.Auth;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services;

namespace WaAccount.Api.Functions;

public class DegiroFunctions(ILogger<DegiroFunctions> logger, UserContext UserContext, IImportService importService, ISalesService salesService)
{
    [Function("Import")]
    public async Task<IActionResult> Import([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "degiro/import")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(Import));

        try
        {
            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file == null || file.Length == 0 || !string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
            {
                return new BadRequestObjectResult("Invalid file. Please provide a valid CSV file.");
            }

            await using var fileStream = file.OpenReadStream();
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await importService.ImportFromCsvAsync(UserContext.UserId, UserContext.UserEmail, UserContext.IdentityProvider, fileStream, cancellationToken);

            if (result.Errors.Count > 0)
            {
                return new BadRequestObjectResult(result);
            }

            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error importing Degiro transactions");
            return new ObjectResult(new { message = "Internal server error occurred while importing file" }) { StatusCode = 500 };
        }
    }

    [Function("GetDegiroSales")]
    public async Task<IActionResult> GetDegiroSales([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/sales")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(GetDegiroSales), UserContext.UserId);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await salesService.GetSalesAsync(UserContext.UserId, cancellationToken);
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving Degiro sales details for user {UserId}", UserContext.UserId);
            return new ObjectResult(new { message = "Internal server error occurred while retrieving sales details" }) { StatusCode = 500 };
        }
    }
}
