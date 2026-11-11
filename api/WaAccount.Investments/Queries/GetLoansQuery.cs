using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetLoansQuery(string UserId) : IRequest<List<LoanItem>>;

public class GetLoansQueryHandler(ILoanRepository loanRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetLoansQuery, List<LoanItem>>
{
    public async Task<List<LoanItem>> Handle(GetLoansQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loans = await loanRepository.GetByUserIdAsync(request.UserId, includeInactive: false, cancellationToken);
        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);

        return loans
            .Select(loan => new LoanItem
            {
                Id = loan.Id,
                AccountId = loan.AccountId,
                Name = loan.Name,
                Purpose = loan.Description ?? string.Empty,
                Balance = state.AccountBalances.TryGetValue(loan.AccountId, out var balance) ? balance : 0m,
                CreatedAt = loan.StartDate,
                UpdatedAt = loan.StartDate
            })
            .OrderBy(item => item.CreatedAt)
            .ToList();
    }
}
