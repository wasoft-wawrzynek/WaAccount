using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetInvestmentsSummaryQuery(string UserId) : IRequest<InvestmentsSummary>;

public class GetInvestmentsSummaryQueryHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IAccountBalancePlnValuationService accountBalancePlnValuationService) : IRequestHandler<GetInvestmentsSummaryQuery, InvestmentsSummary>
{
    public async Task<InvestmentsSummary> Handle(GetInvestmentsSummaryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var allOperations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeInactive: true, cancellationToken);
        var state = LedgerState.Build(allOperations, allAccounts);
        var activeAccounts = allAccounts.Where(item => item.IsActive).ToList();
        var approximatePlnBalances = await accountBalancePlnValuationService.GetApproximatePlnBalancesAsync(allAccounts, state.AccountBalances, cancellationToken);
        var loanAccountIds = activeAccounts
            .Where(item => item.AccountType == WaAccount.Investments.Database.Models.AccountType.Loan)
            .Select(item => item.Id)
            .ToHashSet();

        var totalInLoans = state.AccountBalances
            .Where(item => loanAccountIds.Contains(item.Key) && item.Value > 0)
            .Sum(item => item.Value);

        var activeLoans = state.AccountBalances
            .Count(item => loanAccountIds.Contains(item.Key) && item.Value > 0);

        return new InvestmentsSummary
        {
            MainBalance = state.MainBalance,
            MainBalanceWithEstimatedPln = state.MainBalance + approximatePlnBalances.Values.Sum(value => value ?? 0m),
            TotalDeposited = state.TotalDeposited,
            TotalWithdrawn = state.TotalWithdrawn,
            TotalLoanDisbursed = state.TotalLoanDisbursed,
            TotalLoanRepaid = state.TotalLoanRepaid,
            TotalInLoans = totalInLoans,
            ActiveLoans = activeLoans,
            TotalLoans = loanAccountIds.Count
        };
    }
}
