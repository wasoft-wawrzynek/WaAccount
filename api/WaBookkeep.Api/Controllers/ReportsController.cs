using Microsoft.AspNetCore.Mvc;
using WaBookkeep.Services;

namespace WaBookkeep.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ReportsController : ControllerBase
{
    private readonly ILogger<ReportsController> _logger;
    private readonly IReportsService _reportsService;

    public ReportsController(ILogger<ReportsController> logger, IReportsService reportsService)
    {
        _logger = logger;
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
}
