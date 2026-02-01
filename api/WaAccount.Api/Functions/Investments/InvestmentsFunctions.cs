using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using WaAccount.Api.Auth;
using WaAccount.Investments.Contract;
using WaAccount.Investments.Import.Degiro;
using WaAccount.Investments.Models;
using WaAccount.Investments.Services;

namespace WaAccount.Api.Functions.Investments;

public class InvestmentsFunctions(
    ILogger<InvestmentsFunctions> logger,
    ITransactionService transactionService,
    IReportsService reportsService,
    UserContext userContext)
{
    [Function("Ping")]
    public async Task<HttpResponseData> Ping([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "ping")] HttpRequestData request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for user {UserId}.", nameof(Ping), userContext.UserId);

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync("Alive!");
        return response;
    }

    [Function("ImportDegiroAccount")]
    public async Task<IActionResult> ImportDegiroAccount([HttpTrigger(AuthorizationLevel.Function, "post", Route = "investments/degiro/import")] HttpRequest request)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request.", nameof(ImportDegiroAccount));

        try
        {
            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file == null || file.Length == 0 || Path.GetExtension(file.FileName) != ".csv")
            {
                return new BadRequestObjectResult("Invalid file. Please provide a valid CSV file.");
            }

            var filePath = await SaveCsvAsync(file);
            try
            {
                var reader = new AccountCsvImporter();
                await reader.Execute(filePath);

                if (!reader.Succeeded)
                {
                    return new BadRequestObjectResult(reader.Error);
                }

                var result = new ImportResult
                {
                    Purchases = reader.Transactions.Count(t => t is Trade trade && trade.Quantity > 0),
                    Sales = reader.Transactions.Count(t => t is Trade trade && trade.Quantity < 0),
                    Fees = reader.Transactions.Count(t => t is Fee),
                    Dividends = reader.Transactions.Count(t => t is Dividend),
                    Ignored = reader.IgnoredRows.Count()
                };

                await transactionService.ProcessTransactions(reader.Transactions);
                return new OkObjectResult(result);
            }
            finally
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error importing Degiro account file");
            return new ObjectResult(new { message = "Internal server error occurred while importing file" }) { StatusCode = 500 };
        }
    }

    [Function("GetDividendReport")]
    public async Task<IActionResult> GetDividendReport([HttpTrigger(AuthorizationLevel.Function, "get", Route = "investments/reports/dividends/{year:int}")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for year {Year}.", nameof(GetDividendReport), year);

        try
        {
            var reportBytes = await reportsService.GenerateDividendCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return new FileContentResult(reportBytes, "application/csv")
            {
                FileDownloadName = $"Dividends_{year}.csv"
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating dividend report for year {Year}", year);
            return new ObjectResult(new { message = "Internal server error occurred while generating report" }) { StatusCode = 500 };
        }
    }

    [Function("GetFeesReport")]
    public async Task<IActionResult> GetFeesReport([HttpTrigger(AuthorizationLevel.Function, "get", Route = "investments/reports/fees/{year:int}")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for year {Year}.", nameof(GetFeesReport), year);

        try
        {
            var reportBytes = await reportsService.GenerateFeeCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return new FileContentResult(reportBytes, "application/csv")
            {
                FileDownloadName = $"Fees_{year}.csv"
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating fees report for year {Year}", year);
            return new ObjectResult(new { message = "Internal server error occurred while generating report" }) { StatusCode = 500 };
        }
    }

    [Function("GetSalesReport")]
    public async Task<IActionResult> GetSalesReport([HttpTrigger(AuthorizationLevel.Function, "get", Route = "investments/reports/sales/{year:int}")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for year {Year}.", nameof(GetSalesReport), year);

        try
        {
            var reportBytes = await reportsService.GenerateSaleCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return new FileContentResult(reportBytes, "application/csv")
            {
                FileDownloadName = $"Sales_{year}.csv"
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating sales report for year {Year}", year);
            return new ObjectResult(new { message = "Internal server error occurred while generating report" }) { StatusCode = 500 };
        }
    }

    [Function("GetYearReport")]
    public async Task<IActionResult> GetYearReport([HttpTrigger(AuthorizationLevel.Function, "get", Route = "investments/reports/year/{year:int}")] HttpRequest request, int year)
    {
        logger.LogInformation("{FunctionName} was triggered by HTTP request for year {Year}.", nameof(GetYearReport), year);

        try
        {
            var reportBytes = await reportsService.GenerateYearReport(year);
            return new FileContentResult(reportBytes, "application/vnd.ms-excel")
            {
                FileDownloadName = $"YearReport_{year}.xls"
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error generating year report for year {Year}", year);
            return new ObjectResult(new { message = "Internal server error occurred while generating report" }) { StatusCode = 500 };
        }
    }

    private static async Task<string> SaveCsvAsync(IFormFile file)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.csv");

        using var fileStream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(fileStream);

        return filePath;
    }
}
