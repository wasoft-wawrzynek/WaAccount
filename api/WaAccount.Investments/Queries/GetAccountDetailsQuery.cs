using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetAccountDetailsQuery(string UserId, int AccountId) : IRequest<AccountDetails?>;

public class GetAccountDetailsQueryHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    IAccountBalancePlnValuationService accountBalancePlnValuationService) : IRequestHandler<GetAccountDetailsQuery, AccountDetails?>
{
    public async Task<AccountDetails?> Handle(GetAccountDetailsQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var account = await accountRepository.GetByIdAsync(request.AccountId, request.UserId, cancellationToken);
        if (account is null || account.AccountType == AccountType.Loan)
        {
            return null;
        }

        var allOperations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeInactive: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.AccountType);
        var accountCurrenciesById = allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode);
        var state = ledgerService.BuildState(allOperations, accountKindsById, accountCurrenciesById);
        var projectionsForAccount = state.Operations
            .Where(item =>
                item.SourceAccountId == request.AccountId ||
                item.DestinationAccountId == request.AccountId)
            .ToList();
        var plnValuation = await accountBalancePlnValuationService.BuildAsync([account], state.AccountBalances, state.MainBalance, cancellationToken);
        var accountLookup = OperationMapping.CreateAccountLookup(allAccounts);

        return new AccountDetails
        {
            Id = account.Id,
            Name = account.Name,
            Purpose = account.Description ?? string.Empty,
            CurrencyCode = account.CurrencyCode,
            Kind = account.AccountType.ToContract(),
            Liquidity = account.Liquidity.ToContract(),
            IsArchived = !account.IsActive,
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.CreatedAt,
            Balance = state.AccountBalances.TryGetValue(account.Id, out var balance) ? balance : 0m,
            ApproximateBalancePln = plnValuation.AccountBalances.TryGetValue(account.Id, out var approximateBalancePln)
                ? approximateBalancePln
                : null,
            Operations = projectionsForAccount.Select(item => OperationMapping.ToItem(item, accountLookup)).ToList()
        };
    }
}
