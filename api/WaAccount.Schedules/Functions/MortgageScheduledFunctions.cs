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
        await dbContext.Users.Select(u => u.Id).FirstOrDefaultAsync(cancellationToken);
        logger.LogInformation("Mortgage keep-alive ping executed at {UtcNow}", DateTime.UtcNow);
    }
}
