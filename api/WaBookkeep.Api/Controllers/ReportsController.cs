using Microsoft.AspNetCore.Mvc;
using WaBookkeep.Database.Repositories;
using WaBookkeep.Services;
using WaBookkeep.Reports;

namespace WaBookkeep.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ReportsController : ControllerBase
{
    private readonly ILogger<ReportsController> _logger;
    private readonly ITransactionRepository _repository;
    private readonly IReportsService _reportsService;

    public ReportsController(ILogger<ReportsController> logger, ITransactionRepository transactionRepository, IReportsService reportsService)
    {
        _logger = logger;
        _repository = transactionRepository;
        _reportsService = reportsService;
    }

    [HttpGet("dividends/{year}")]
    public async Task<IActionResult> GetDividendReport(int year)
    {
        var reportBytes = await _reportsService.GenerateDividendCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        return File(reportBytes, "application/csv", $"Dividends_{year}.csv");
    }

    [HttpGet("fees/{year}")]
    public async Task<IActionResult> GetFeesReport(int year)
    {
        var reportBytes = await _reportsService.GenerateFeeCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        return File(reportBytes, "application/csv", $"Fees_{year}.csv");
    }

    [HttpGet("sales/{year}")]
    public async Task<IActionResult> GetSalesReport(int year)
    {
        var reportBytes = await _reportsService.GenerateSaleCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        return File(reportBytes, "application/csv", $"Sales_{year}.csv");
    }

    [HttpGet("year/{year}")]
    public async Task<IActionResult> GetYearReport(int year)
    {
        var dividends = await _repository.GetDividends(new DateTime(year, 1, 1), new DateTime(year, 12, 31, 23, 59, 59));
        var fees = await _repository.GetFees(new DateTime(year, 1, 1), new DateTime(year, 12, 31, 23, 59, 59));
        var sales = await _repository.GetSales(new DateTime(year, 1, 1), new DateTime(year, 12, 31, 23, 59, 59));

        var report = new YearReport(dividends, fees, sales);

        var reportBytes = report.GenerateXls();
        return File(reportBytes, "application/csv", $"YearReport_{year}.xls");
    }
}
