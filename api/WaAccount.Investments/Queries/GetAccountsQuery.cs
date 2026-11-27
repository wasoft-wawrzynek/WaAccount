using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetAccountsQuery(string UserId, bool IncludeArchived) : IRequest<List<AccountItem>>;

public class GetAccountsQueryHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IAccountBalancePlnValuationService accountBalancePlnValuationService) : IRequestHandler<GetAccountsQuery, List<AccountItem>>
{
    public async Task<List<AccountItem>> Handle(GetAccountsQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var allOperations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeInactive: true, cancellationToken);
        var state = LedgerState.Build(allOperations, allAccounts);
        var accounts = request.IncludeArchived ? allAccounts : allAccounts.Where(item => item.IsActive).ToList();
        var approximatePlnBalances = await accountBalancePlnValuationService.GetApproximatePlnBalancesAsync(accounts, state.AccountBalances, cancellationToken);

        return accounts
            .Select(account => new AccountItem
            {
                Id = account.Id,
                Name = account.Name,
                Purpose = account.Description ?? string.Empty,
                CurrencyCode = account.CurrencyCode,
                Kind = account.AccountType.ToContract(),
                Liquidity = account.Liquidity.ToContract(),
                IsArchived = !account.IsActive,
                Balance = state.AccountBalances.TryGetValue(account.Id, out var balance) ? balance : 0m,
                ApproximateBalancePln = approximatePlnBalances.TryGetValue(account.Id, out var approximateBalancePln)
                    ? approximateBalancePln
                    : null,
                CreatedAt = account.CreatedAt,
                UpdatedAt = account.CreatedAt
            })
            .ToList();
    }
}
