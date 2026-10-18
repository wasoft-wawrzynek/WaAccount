using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetInvestmentsSummaryQuery(string UserId) : IRequest<InvestmentsSummary>;

public class GetInvestmentsSummaryQueryHandler(ILoanRepository loanRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetInvestmentsSummaryQuery, InvestmentsSummary>
{
    public async Task<InvestmentsSummary> Handle(GetInvestmentsSummaryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);
        var loans = await loanRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        return new InvestmentsSummary
        {
            MainBalance = state.MainBalance,
            TotalDeposited = state.TotalDeposited,
            TotalWithdrawn = state.TotalWithdrawn,
            TotalLoanDisbursed = state.TotalLoanDisbursed,
            TotalLoanRepaid = state.TotalLoanRepaid,
            TotalInLoans = state.TotalInLoans,
            ActiveLoans = state.LoanBalances.Count(item => item.Value > 0),
            TotalLoans = loans.Count
        };
    }
}
