using Microsoft.AspNetCore.Mvc;
using WaBookkeep.Import.Degiro;
using WaBookkeep.Models;
using WaBookkeep.Services;

namespace WaBookkeep.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class DegiroController : ControllerBase
{
    private readonly ILogger<DegiroController> _logger;
    private readonly ITransactionService _transactionService;

    public DegiroController(ILogger<DegiroController> logger, ITransactionService transactionService)
    {
        _logger = logger;
        _transactionService = transactionService;
    }

    [HttpPost("account")]
    public async Task<IActionResult> ImportAccountFile([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0 || Path.GetExtension(file.FileName) != ".csv")
        {
            return BadRequest();
        }

        var filePath = await SaveCsv(file);
        try
        {
            var reader = new AccountCsvImporter();
            await reader.Execute(filePath);

            if (!reader.Succeeded)
            {
                return BadRequest(reader.Error);
            }

            var result = new ImportResult
            {
                Purchases = reader.Transactions.Count(t => t is Trade trade && trade.Quantity > 0),
                Sales = reader.Transactions.Count(t => t is Trade trade && trade.Quantity < 0),
                Fees = reader.Transactions.Count(t => t is Fee),
                Dividends = reader.Transactions.Count(t => t is Dividend),
                Ignored = reader.IgnoredRows.Count()
            };

            await _transactionService.ProcessTransactions(reader.Transactions);
            return Ok(result);
        }
        finally
        {
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
    }

    private async Task<string> SaveCsv(IFormFile file)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.csv");

        using var fileStream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(fileStream);

        return filePath;
    }
}
