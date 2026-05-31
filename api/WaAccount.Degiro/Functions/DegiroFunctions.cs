using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Auth;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Services;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Functions;

public class DegiroFunctions(ILogger<DegiroFunctions> logger, UserContext userContext, IDegiroAccessService accessService, ISender sender, IServiceScopeFactory scopeFactory, IImportJobStore importJobStore)
{
    [Function("Degiro_Import")]
    public async Task<IActionResult> Import([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "degiro/import")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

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

        var jobId = importJobStore.Create(userContext.UserId);

        _ = Task.Run(async () =>
        {
            try
            {
                importJobStore.MarkProcessing(jobId);

                using var scope = scopeFactory.CreateScope();
                var scopedSender = scope.ServiceProvider.GetRequiredService<ISender>();
                var progress = new Progress<ImportProgressUpdate>(update => importJobStore.ReportProgress(jobId, update.ProcessedRows, update.TotalRows));

                var result = await scopedSender.Send(new ImportFromCsvCommand(userContext.UserId, userContext.UserEmail, userContext.IdentityProvider, csvMemoryStream, progress), CancellationToken.None);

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

    [Function("Degiro_GetImportStatus")]
    public async Task<IActionResult> GetImportStatus([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "degiro/import/{jobId:guid}")] HttpRequest request, Guid jobId)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        if (!importJobStore.TryGet(userContext.UserId, jobId, out var status))
        {
            return new NotFoundObjectResult(new { message = "Import job not found." });
        }

        return new OkObjectResult(status);
    }

    [Function("Degiro_GetSales")]
    public async Task<IActionResult> GetDegiroSales([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/sales")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetSalesQuery(userContext.UserId), request.HttpContext?.RequestAborted ?? CancellationToken.None);
        return new OkObjectResult(result);
    }

    [Function("Degiro_GetDividends")]
    public async Task<IActionResult> GetDegiroDividends([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/dividends")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetDividendHistoryQuery(userContext.UserId), request.HttpContext?.RequestAborted ?? CancellationToken.None);
        return new OkObjectResult(result);
    }

    [Function("Degiro_GetFees")]
    public async Task<IActionResult> GetDegiroFees([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/fees")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetFeeHistoryQuery(userContext.UserId), request.HttpContext?.RequestAborted ?? CancellationToken.None);
        return new OkObjectResult(result);
    }

    [Function("Degiro_GetPitYearSummaries")]
    public async Task<IActionResult> GetDegiroPitYearSummaries([HttpTrigger(AuthorizationLevel.Function, "get", Route = "degiro/reports/pit")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetPitYearSummariesQuery(userContext.UserId), request.HttpContext?.RequestAborted ?? CancellationToken.None);
        return new OkObjectResult(result);
    }

    [Function("Degiro_ExportToGoogle")]
    public async Task<IActionResult> ExportDegiroYearSummary([HttpTrigger(AuthorizationLevel.Function, "post", Route = "degiro/export/{year:int}")] HttpRequest request, int year)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new ExportYearSummaryCommand(userContext.UserId, year), request.HttpContext?.RequestAborted ?? CancellationToken.None);
        return new OkObjectResult(result);
    }

    [Function("Degiro_ExportToExcel")]
    public async Task<IActionResult> ExportDegiroYearSummaryExcel([HttpTrigger(AuthorizationLevel.Function, "post", Route = "degiro/export/{year:int}/excel")] HttpRequest request, int year)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserEmail ?? string.Empty))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new ExportYearSummaryExcelCommand(userContext.UserId, year), request.HttpContext?.RequestAborted ?? CancellationToken.None);
        return new FileContentResult(result.Content, result.ContentType) { FileDownloadName = result.FileName };
    }
}
