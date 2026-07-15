using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WaAccount.Degiro.Database;

namespace WaAccount.Schedules.Functions;

public class DegiroScheduledFunctions(ILogger<DegiroScheduledFunctions> logger, InvestmentsDbContext dbContext)
{
    [Function("Degiro_KeepAlive")]
    public async Task KeepAlive([TimerTrigger("0 30 2 * * *")] TimerInfo timerInfo, CancellationToken cancellationToken)
    {
        await dbContext.Users.Select(u => u.Id).FirstOrDefaultAsync(cancellationToken);
        logger.LogInformation("Degiro keep-alive ping executed at {UtcNow}", DateTime.UtcNow);
    }
}
