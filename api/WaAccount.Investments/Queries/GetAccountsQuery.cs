using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetAccountsQuery(string UserId, bool IncludeArchived) : IRequest<List<AccountItem>>;

public class GetAccountsQueryHandler(
    IInvestmentAccountRepository accountRepository,
    IInvestmentsLedgerService ledgerService,
    IAccountBalancePlnValuationService accountBalancePlnValuationService) : IRequestHandler<GetAccountsQuery, List<AccountItem>>
{
    public async Task<List<AccountItem>> Handle(GetAccountsQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, request.IncludeArchived, cancellationToken);
        var plnValuation = await accountBalancePlnValuationService.BuildAsync(accounts, state.AccountBalances, state.MainBalance, cancellationToken);

        return accounts
            .Select(account => new AccountItem
            {
                Id = account.Id,
                Name = account.Name,
                Purpose = account.Purpose,
                CurrencyCode = account.CurrencyCode,
                Kind = account.Kind.ToContract(),
                Liquidity = account.Liquidity.ToContract(),
                IsArchived = account.IsArchived,
                Balance = state.AccountBalances.TryGetValue(account.Id, out var balance) ? balance : 0m,
                ApproximateBalancePln = plnValuation.ApproximateBalancePlnByAccountId.TryGetValue(account.Id, out var approximateBalancePln)
                    ? approximateBalancePln
                    : null,
                CreatedAt = account.CreatedAt,
                UpdatedAt = account.UpdatedAt
            })
            .ToList();
    }
}
