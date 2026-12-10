using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Investments.Configuration;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

public interface IYearlyInterestAccrualService
{
    /// <summary>
    /// Books the year-end interest on every active self loan with a positive balance, skipping loans already accrued for the year.
    /// </summary>
    Task<YearlyInterestAccrualResult> AccrueForYearAsync(int year, CancellationToken cancellationToken = default);
}

public class YearlyInterestAccrualResult
{
    public int Year { get; set; }

    public int ProcessedUsers { get; set; }

    public int ProcessedLoans { get; set; }

    public int AccruedOperations { get; set; }

    public int SkippedOperations { get; set; }

    public int FailedOperations { get; set; }

    public decimal TotalAccruedAmount { get; set; }
}

public class YearlyInterestAccrualService(IUserRepository userRepository, ILoanRepository loanRepository, IOperationRepository operationRepository, IAccountRepository accountRepository, IOptions<InvestmentsOptions> options, ILogger<YearlyInterestAccrualService> logger) : IYearlyInterestAccrualService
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

            var operations = await operationRepository.GetByUserIdAsync(user.Id, cancellationToken);
            var accounts = await accountRepository.GetByUserIdAsync(user.Id, includeInactive: true, cancellationToken);
            var state = LedgerState.Build(operations, accounts);
            var loans = await loanRepository.GetByUserIdAsync(user.Id, includeInactive: false, cancellationToken);

            foreach (var loan in loans)
            {
                result.ProcessedLoans++;

                if (!state.AccountBalances.TryGetValue(loan.AccountId, out var loanBalance) || loanBalance <= 0)
                {
                    result.SkippedOperations++;
                    continue;
                }

                if (HasInterestAccrual(operations, loan.AccountId, year))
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

                var operation = new Operation
                {
                    UserId = user.Id,
                    Type = OperationType.LoanInterestAccrual,
                    Date = accrualTimestampUtc,
                    Description = $"Year-end interest accrual ({year})",
                    CreatedAt = DateTime.UtcNow,
                    InternalOperationEntries =
                    [
                        new InternalOperationEntry
                        {
                            AccountId = loan.AccountId,
                            Amount = interestAmount,
                        }
                    ],
                    ExternalOperationEntries = []
                };

                try
                {
                    // Loan accounts can't hold market valuations, so no valuation rebalancing is needed here.
                    await operationRepository.AddAsync(operation, cancellationToken: cancellationToken);
                    result.AccruedOperations++;
                    result.TotalAccruedAmount += interestAmount;
                }
                catch (DbUpdateException exception)
                {
                    result.FailedOperations++;
                    logger.LogWarning(
                        exception,
                        "Failed to save year-end interest accrual for loan {LoanId} (account {AccountId}) of user {UserId}, year {Year}.",
                        loan.Id,
                        loan.AccountId,
                        user.Id,
                        year);
                }
            }
        }

        logger.LogInformation(
            "Yearly interest accrual finished for year {Year}. Users={Users}, Loans={Loans}, AccruedOperations={AccruedOperations}, Skipped={SkippedOperations}, Failed={FailedOperations}, Amount={TotalAccruedAmount}",
            result.Year,
            result.ProcessedUsers,
            result.ProcessedLoans,
            result.AccruedOperations,
            result.SkippedOperations,
            result.FailedOperations,
            result.TotalAccruedAmount);

        return result;
    }

    private static bool HasInterestAccrual(IEnumerable<Operation> operations, int loanAccountId, int year) => operations.Any(operation =>
        operation.Type == OperationType.LoanInterestAccrual &&
        operation.Date.Year == year &&
        operation.InternalOperationEntries.Any(entry => entry.AccountId == loanAccountId && entry.Amount > 0));

    private static DateTime GetWarsawYearEndUtc(int year) => TimeZoneInfo.ConvertTimeToUtc(
        new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Unspecified),
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"));
}
