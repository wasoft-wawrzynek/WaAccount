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
        string reportFile = null;
        try
        {
            reportFile = await _reportsService.GenerateDividendCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return await ReturnCsvFile(reportFile, $"Dividends_{year}.csv");
        }
        finally
        {
            if (reportFile != null && System.IO.File.Exists(reportFile))
            {
                System.IO.File.Delete(reportFile);
            }
        }
    }

    [HttpGet("fees/{year}")]
    public async Task<IActionResult> GetFeesReport(int year)
    {
        string reportFile = null;
        try
        {
            reportFile = await _reportsService.GenerateFeeCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return await ReturnCsvFile(reportFile, $"Fees_{year}.csv");
        }
        finally
        {
            if (reportFile != null && System.IO.File.Exists(reportFile))
            {
                System.IO.File.Delete(reportFile);
            }
        }
    }

    [HttpGet("sales/{year}")]
    public async Task<IActionResult> GetSalesReport(int year)
    {
        string reportFile = null;
        try
        {
            reportFile = await _reportsService.GenerateSaleCsv(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return await ReturnCsvFile(reportFile, $"Sales_{year}.csv");
        }
        finally
        {
            if (reportFile != null && System.IO.File.Exists(reportFile))
            {
                System.IO.File.Delete(reportFile);
            }
        }
    }

    private async Task<IActionResult> ReturnCsvFile(string sourceFilePath, string targetFileName)
    {
        if (sourceFilePath == null || !System.IO.File.Exists(sourceFilePath))
        {
            return NotFound();
        }

        var bytes = await System.IO.File.ReadAllBytesAsync(sourceFilePath);
        return File(bytes, "application/csv", targetFileName);
    }
}
