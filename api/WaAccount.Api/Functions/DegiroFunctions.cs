using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WaAccount.Api.Auth;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Api.Functions;

public class DegiroFunctions(ILogger<DegiroFunctions> logger, UserContext UserContext, ISender sender, IServiceScopeFactory scopeFactory, IImportJobStore importJobStore)
{
    [Function("Import")]
    public async Task<IActionResult> Import([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "degiro/import")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(Import));

        try
        {
            if (string.IsNullOrWhiteSpace(UserContext.UserId))
            {
                return new UnauthorizedResult();
            }

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file == null || file.Length == 0 || !string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
            {
                return new BadRequestObjectResult("Invalid file. Please provide a valid CSV file.");
            }

            await using var uploadedFileStream = file.OpenReadStream();
            var csvMemoryStream = new MemoryStream();
            await uploadedFileStream.CopyToAsync(csvMemoryStream);
            csvMemoryStream.Position = 0;

            var userId = UserContext.UserId;
            var userEmail = UserContext.UserEmail;
            var identityProvider = UserContext.IdentityProvider;
            var jobId = importJobStore.Create(userId);

            _ = Task.Run(async () =>
            {
                try
                {
                    importJobStore.MarkProcessing(jobId);

                    using var scope = scopeFactory.CreateScope();
                    var scopedSender = scope.ServiceProvider.GetRequiredService<ISender>();
                    var progress = new Progress<ImportProgressUpdate>(update =>
                        importJobStore.ReportProgress(jobId, update.ProcessedRows, update.TotalRows));

                    var result = await scopedSender.Send(
                        new ImportFromCsvCommand(userId, userEmail, identityProvider, csvMemoryStream, progress),
                        CancellationToken.None);

                    importJobStore.MarkCompleted(jobId, result);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error importing Degiro transactions for job {JobId}", jobId);
                    importJobStore.MarkFailed(jobId, "Internal server error occurred while importing file");
                }
                finally
                {
                    await csvMemoryStream.DisposeAsync();
                }
            });

            return new ObjectResult(new { jobId, status = ImportJobStates.Queued })
            {
                StatusCode = StatusCodes.Status202Accepted
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error scheduling Degiro transactions import");
            return new ObjectResult(new { message = "Internal server error occurred while importing file" }) { StatusCode = 500 };
        }
    }

    [Function("GetImportStatus")]
    public IActionResult GetImportStatus([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "degiro/import/{jobId:guid}")] HttpRequest request, Guid jobId)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}, job {JobId}.", nameof(GetImportStatus), UserContext.UserId, jobId);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        if (!importJobStore.TryGet(UserContext.UserId, jobId, out var status))
        {
            return new NotFoundObjectResult(new { message = "Import job not found." });
        }

        return new OkObjectResult(status);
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
            var result = await sender.Send(new GetSalesQuery(UserContext.UserId), cancellationToken);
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
            var result = await sender.Send(new GetDividendHistoryQuery(UserContext.UserId), cancellationToken);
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
            var result = await sender.Send(new GetFeeHistoryQuery(UserContext.UserId), cancellationToken);
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving Degiro fee history for user {UserId}", UserContext.UserId);
            return new ObjectResult(new { message = "Internal server error occurred while retrieving fee history" }) { StatusCode = 500 };
        }
    }

    [Function("GetPitYearSummaries")]
    public async Task<IActionResult> GetDegiroPitYearSummaries([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/reports/pit")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(GetDegiroPitYearSummaries), UserContext.UserId);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await sender.Send(new GetPitYearSummariesQuery(UserContext.UserId), cancellationToken);
            return new OkObjectResult(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving Degiro PIT year summaries for user {UserId}", UserContext.UserId);
            return new ObjectResult(new { message = "Internal server error occurred while retrieving PIT year summaries" }) { StatusCode = 500 };
        }
    }

    [Function("ExportToGoogle")]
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
            var result = await sender.Send(new ExportYearSummaryCommand(UserContext.UserId, year), cancellationToken);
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

    [Function("ExportToExcel")]
    public async Task<IActionResult> ExportDegiroYearSummaryExcel([HttpTrigger(AuthorizationLevel.Function, "post", Route = "degiro/export/{year:int}/excel")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}, year {Year}.", nameof(ExportDegiroYearSummaryExcel), UserContext.UserId, year);

        if (string.IsNullOrWhiteSpace(UserContext.UserId))
        {
            return new UnauthorizedResult();
        }

        try
        {
            var cancellationToken = request.HttpContext?.RequestAborted ?? CancellationToken.None;
            var result = await sender.Send(new ExportYearSummaryExcelCommand(UserContext.UserId, year), cancellationToken);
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
