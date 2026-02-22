using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Api.Auth;
using WaAccount.Degiro.Services;

namespace WaAccount.Api.Functions;

public class DegiroFunctions(ILogger<DegiroFunctions> logger, UserContext UserContext, 
    IImportService importService, ISalesService salesService,
    IDividendService dividendService, IFeeService feeService, 
    IYearExportService degiroYearExportService, IYearExcelExportService degiroYearExcelExportService)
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

    [Function("GetSales")]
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

    [Function("GetDividends")]
    public async Task<IActionResult> GetDegiroDividends([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/dividends")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(GetDegiroDividends), UserContext.UserId);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await dividendService.GetDividendHistoryAsync(UserContext.UserId, cancellationToken);
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving Degiro dividend history for user {UserId}", UserContext.UserId);
            return new ObjectResult(new { message = "Internal server error occurred while retrieving dividend history" }) { StatusCode = 500 };
        }
    }

    [Function("GetFees")]
    public async Task<IActionResult> GetDegiroFees([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/fees")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(GetDegiroFees), UserContext.UserId);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await feeService.GetFeeHistoryAsync(UserContext.UserId, cancellationToken);
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving Degiro fee history for user {UserId}", UserContext.UserId);
            return new ObjectResult(new { message = "Internal server error occurred while retrieving fee history" }) { StatusCode = 500 };
        }
    }

    [Function("ExportYearSummary")]
    public async Task<IActionResult> ExportDegiroYearSummary([HttpTrigger(AuthorizationLevel.Function, "post", Route = "degiro/export/{year:int}")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}, year {Year}.", nameof(ExportDegiroYearSummary), UserContext.UserId, year);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await degiroYearExportService.ExportYearSummaryAsync(UserContext.UserId, year, cancellationToken);
            return new OkObjectResult(result);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            logger.LogWarning(ex, "Invalid year value provided for Degiro export by user {UserId}: {Year}", UserContext.UserId, year);
            return new BadRequestObjectResult(new { message = "Invalid year value." });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Configuration or export precondition failed for user {UserId}, year {Year}", UserContext.UserId, year);
            return new BadRequestObjectResult(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error exporting Degiro year summary for user {UserId}, year {Year}", UserContext.UserId, year);
            return new ObjectResult(new { message = "Internal server error occurred while exporting Degiro summary" }) { StatusCode = 500 };
        }
    }

    [Function("ExportYearSummaryExcel")]
    public async Task<IActionResult> ExportDegiroYearSummaryExcel([HttpTrigger(AuthorizationLevel.Function, "post", Route = "degiro/export/excel/{year:int}")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}, year {Year}.", nameof(ExportDegiroYearSummaryExcel), UserContext.UserId, year);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await degiroYearExcelExportService.ExportYearSummaryAsync(UserContext.UserId, year, cancellationToken);
            return new FileContentResult(result.Content, result.ContentType) { FileDownloadName = result.FileName };
        }
        catch (ArgumentOutOfRangeException ex)
        {
            logger.LogWarning(ex, "Invalid year value provided for Degiro Excel export by user {UserId}: {Year}", UserContext.UserId, year);
            return new BadRequestObjectResult(new { message = "Invalid year value." });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Export precondition failed for Excel export for user {UserId}, year {Year}", UserContext.UserId, year);
            return new BadRequestObjectResult(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error exporting Degiro year summary to Excel for user {UserId}, year {Year}", UserContext.UserId, year);
            return new ObjectResult(new { message = "Internal server error occurred while exporting Degiro Excel summary" }) { StatusCode = 500 };
        }
    }
}
