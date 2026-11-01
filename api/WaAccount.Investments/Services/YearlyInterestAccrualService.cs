using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Investments.Configuration;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

public interface IYearlyInterestAccrualService
{
    Task<YearlyInterestAccrualResult> AccrueForYearAsync(int year, CancellationToken cancellationToken = default);
}

public class YearlyInterestAccrualResult
{
    public int Year { get; set; }

    public int ProcessedUsers { get; set; }

    public int ProcessedLoans { get; set; }

    public int AccruedOperations { get; set; }

    public int SkippedOperations { get; set; }

    public decimal TotalAccruedAmount { get; set; }
}

public class YearlyInterestAccrualService(IUserRepository userRepository, IInvestmentAccountRepository accountRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService, IOptions<InvestmentsOptions> options, ILogger<YearlyInterestAccrualService> logger) : IYearlyInterestAccrualService
{
    public async Task<YearlyInterestAccrualResult> AccrueForYearAsync(int year, CancellationToken cancellationToken = default)
    {
        var result = new YearlyInterestAccrualResult { Year = year };
        var accrualTimestampUtc = GetWarsawYearEndUtc(year);

        var ratePercent = options.Value.SelfLoanInterestRate;
        if (ratePercent <= 0)
        {
            logger.LogInformation("Self loan yearly interest accrual skipped because configured rate is {RatePercent}.", ratePercent);
            return result;
        }

        var annualRate = ratePercent / 100m;
        var users = await userRepository.GetAllAsync(cancellationToken);

        foreach (var user in users)
        {
            result.ProcessedUsers++;

            var state = await ledgerService.BuildStateAsync(user.Id, cancellationToken);
            var loans = (await accountRepository.GetByUserIdAsync(user.Id, includeArchived: false, cancellationToken))
                .Where(item => item.Kind == InvestmentAccountKind.Loan)
                .ToList();

            foreach (var loan in loans)
            {
                result.ProcessedLoans++;

                if (!state.AccountBalances.TryGetValue(loan.Id, out var loanBalance) || loanBalance <= 0)
                {
                    result.SkippedOperations++;
                    continue;
                }

                if (await operationRepository.HasInterestAccrualAsync(loan.Id, year, cancellationToken))
                {
                    result.SkippedOperations++;
                    continue;
                }

                var interestAmount = decimal.Round(loanBalance * annualRate, 2, MidpointRounding.AwayFromZero);
                if (interestAmount <= 0)
                {
                    result.SkippedOperations++;
                    continue;
                }

                var operation = new InvestmentOperation
                {
                    UserId = user.Id,
                    DestinationAccountId = loan.Id,
                    Type = InvestmentOperationType.LoanInterestAccrual,
                    Amount = interestAmount,
                    Date = accrualTimestampUtc,
                    InterestYear = year,
                    Notes = $"Year-end interest accrual ({year})",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                try
                {
                    await operationRepository.AddAsync(operation, cancellationToken);
                    result.AccruedOperations++;
                    result.TotalAccruedAmount += interestAmount;
                }
                catch (DbUpdateException)
                {
                    result.SkippedOperations++;
                }
            }
        }

        logger.LogInformation(
            "Yearly interest accrual finished for year {Year}. Users={Users}, Loans={Loans}, AccruedOperations={AccruedOperations}, Skipped={SkippedOperations}, Amount={TotalAccruedAmount}",
            result.Year,
            result.ProcessedUsers,
            result.ProcessedLoans,
            result.AccruedOperations,
            result.SkippedOperations,
            result.TotalAccruedAmount);

        return result;
    }

    private static DateTime GetWarsawYearEndUtc(int year)
    {
        var warsawYearEnd = new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Unspecified);

        try
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
            return TimeZoneInfo.ConvertTimeToUtc(warsawYearEnd, zone);
        }
        catch (TimeZoneNotFoundException)
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            return TimeZoneInfo.ConvertTimeToUtc(warsawYearEnd, zone);
        }
    }
}
