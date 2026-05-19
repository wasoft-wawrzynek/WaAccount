using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database;

namespace WaAccount.Schedules.Functions;

public class MortgageScheduledFunctions(ILogger<MortgageScheduledFunctions> logger, MortgageDbContext dbContext)
{
    [Function("Mortgage_KeepAlive")]
    public async Task KeepAlive([TimerTrigger("0 0 2 * * *")] TimerInfo timerInfo, CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
        logger.LogInformation("Mortgage keep-alive ping executed at {UtcNow}", DateTime.UtcNow);
    }
}
