using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Time;
using WaAccount.Investments.Services;

namespace WaAccount.Schedules.Functions;

public class InvestmentsScheduledFunctions(ILogger<InvestmentsScheduledFunctions> logger, IYearlyInterestAccrualService yearlyInterestAccrualService, TimeProvider timeProvider)
{
    [Function("Investments_AccrueYearlyLoanInterest")]
    public async Task AccrueYearlyLoanInterest([TimerTrigger("0 0 * * * *")] TimerInfo timerInfo, CancellationToken cancellationToken)
    {
        var warsawNow = WarsawTime.Now(timeProvider);
        if (warsawNow.Month != 12 || warsawNow.Day != 31)
        {
            return;
        }

        var result = await yearlyInterestAccrualService.AccrueForYearAsync(warsawNow.Year, cancellationToken);

        logger.LogInformation(
            "Investments yearly loan interest accrual finished. Year={Year}, Users={Users}, Loans={Loans}, AccruedOperations={AccruedOperations}, Skipped={SkippedOperations}, Failed={FailedOperations}, Amount={TotalAccruedAmount}",
            result.Year,
            result.ProcessedUsers,
            result.ProcessedLoans,
            result.AccruedOperations,
            result.SkippedOperations,
            result.FailedOperations,
            result.TotalAccruedAmount);
    }
}
