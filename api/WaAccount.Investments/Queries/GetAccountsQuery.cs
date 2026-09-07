using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetAccountsQuery(string UserId) : IRequest<IReadOnlyList<AccountDto>>;

public class GetAccountsQueryHandler(
    IRetirementAccountRepository accountRepository,
    IRetirementTransactionRepository transactionRepository,
    AccountAccessRepository accessRepository) : IRequestHandler<GetAccountsQuery, IReadOnlyList<AccountDto>>
{
    public async Task<IReadOnlyList<AccountDto>> Handle(GetAccountsQuery request, CancellationToken cancellationToken)
    {
        // Own accounts
        var ownAccounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var transactions = await transactionRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var result = ownAccounts.Select(a => MapToDto(a, transactions, isReadOnly: false)).ToList();

        // Shared read-only accounts
        var sharedIds = await accessRepository.GetAccessibleAccountIdsAsync(request.UserId, cancellationToken);
        if (sharedIds.Count > 0)
        {
            var sharedAccounts = await accountRepository.GetByIdsAsync(sharedIds, cancellationToken);
            var sharedTransactions = await transactionRepository.GetByAccountIdsAsync(sharedIds, cancellationToken);
            result.AddRange(sharedAccounts.Select(a => MapToDto(a, sharedTransactions, isReadOnly: true)));
        }

        return result;
    }

    internal static AccountDto MapToDto(RetirementAccount account, IEnumerable<RetirementTransaction> allTransactions, bool isReadOnly = false)
    {
        var (valuePln, valueForeign) = CalculateCurrentValue(account, allTransactions);
        return new AccountDto(
            account.Id,
            account.Name,
            account.Description,
            account.Currency,
            account.AccountType.ToString(),
            account.LiquidityType.ToString(),
            account.IsActive,
            account.SortOrder,
            valuePln,
            valueForeign,
            isReadOnly
        );
    }

    internal static (decimal ValuePln, decimal? ValueForeign) CalculateCurrentValue(RetirementAccount account, IEnumerable<RetirementTransaction> allTransactions)
    {
        var isPlnAccount = string.Equals(account.Currency, "PLN", StringComparison.OrdinalIgnoreCase);
        decimal valuePln = 0;
        decimal valueForeign = 0;

        var accountTransactions = allTransactions
            .Where(t => t.AccountId == account.Id || t.TargetAccountId == account.Id)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.CreatedAt)
            .ToList();

        foreach (var t in accountTransactions)
        {
            switch (t.TransactionType)
            {
                case TransactionType.PortfolioValuationSnapshot:
                    if (t.AccountId == account.Id)
                    {
                        valuePln = t.AmountPln;
                        valueForeign = t.AmountForeign ?? t.AmountPln;
                    }
                    break;

                case TransactionType.ExternalDeposit:
                case TransactionType.InterestCredit:
                    valuePln += t.AmountPln;
                    if (!isPlnAccount) valueForeign += t.AmountForeign ?? 0;
                    break;

                case TransactionType.ExternalWithdrawal:
                    valuePln -= t.AmountPln;
                    if (!isPlnAccount) valueForeign -= t.AmountForeign ?? 0;
                    break;

                case TransactionType.InternalTransfer:
                    if (t.AccountId == account.Id)
                    {
                        valuePln -= t.AmountPln;
                        if (!isPlnAccount) valueForeign -= t.AmountForeign ?? 0;
                    }
                    else if (t.TargetAccountId == account.Id)
                    {
                        valuePln += t.AmountPln;
                        if (!isPlnAccount) valueForeign += t.AmountForeign ?? 0;
                    }
                    break;
            }
        }

        return (valuePln, isPlnAccount ? null : valueForeign);
    }
}
