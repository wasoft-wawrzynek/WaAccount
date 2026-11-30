using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Services;

namespace WaAccount.Schedules.Functions;

public class InvestmentsScheduledFunctions(ILogger<InvestmentsScheduledFunctions> logger, IYearlyInterestAccrualService yearlyInterestAccrualService)
{
    [Function("Investments_AccrueYearlyLoanInterest")]
    public async Task AccrueYearlyLoanInterest([TimerTrigger("0 0 * * * *")] TimerInfo timerInfo, CancellationToken cancellationToken)
    {
        var warsawNow = GetWarsawNow();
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

    private static DateTime GetWarsawNow()
    {
        var utcNow = DateTime.UtcNow;

        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);
        }
        catch (TimeZoneNotFoundException)
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            return TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);
        }
    }
}
