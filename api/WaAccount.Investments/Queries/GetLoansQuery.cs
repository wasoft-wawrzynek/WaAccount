using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetLoansQuery(string UserId) : IRequest<List<LoanItem>>;

public class GetLoansQueryHandler(IInvestmentAccountRepository accountRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetLoansQuery, List<LoanItem>>
{
    public async Task<List<LoanItem>> Handle(GetLoansQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var loans = (await accountRepository.GetByUserIdAsync(request.UserId, includeArchived: false, cancellationToken))
            .Where(item => item.Kind == InvestmentAccountKind.Loan)
            .ToList();
        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);

        return loans
            .Select(loan => new LoanItem
            {
                Id = loan.Id,
                Name = loan.Name,
                Purpose = loan.Purpose,
                Balance = state.AccountBalances.TryGetValue(loan.Id, out var balance) ? balance : 0m,
                CreatedAt = loan.CreatedAt,
                UpdatedAt = loan.UpdatedAt
            })
            .OrderBy(item => item.CreatedAt)
            .ToList();
    }
}
