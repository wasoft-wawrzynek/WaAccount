using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetInvestmentsSummaryQuery(string UserId) : IRequest<InvestmentsSummary>;

public class GetInvestmentsSummaryQueryHandler(IInvestmentAccountRepository accountRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetInvestmentsSummaryQuery, InvestmentsSummary>
{
    public async Task<InvestmentsSummary> Handle(GetInvestmentsSummaryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, includeArchived: false, cancellationToken);
        var loanAccountIds = accounts
            .Where(item => item.Kind == WaAccount.Investments.Database.Models.InvestmentAccountKind.Loan)
            .Select(item => item.Id)
            .ToHashSet();

        var mainBalance = state.AccountBalances
            .Where(item => !loanAccountIds.Contains(item.Key))
            .Sum(item => item.Value);

        var totalInLoans = state.AccountBalances
            .Where(item => loanAccountIds.Contains(item.Key) && item.Value > 0)
            .Sum(item => item.Value);

        var activeLoans = state.AccountBalances
            .Count(item => loanAccountIds.Contains(item.Key) && item.Value > 0);

        return new InvestmentsSummary
        {
            MainBalance = mainBalance,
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
