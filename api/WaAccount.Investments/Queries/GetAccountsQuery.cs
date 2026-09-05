using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetAccountsQuery(string UserId) : IRequest<IReadOnlyList<AccountDto>>;

public class GetAccountsQueryHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository) : IRequestHandler<GetAccountsQuery, IReadOnlyList<AccountDto>>
{
    public async Task<IReadOnlyList<AccountDto>> Handle(GetAccountsQuery request, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var transactions = await transactionRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        return accounts.Select(a => MapToDto(a, transactions)).ToList();
    }

    internal static AccountDto MapToDto(RetirementAccount account, IEnumerable<RetirementTransaction> allTransactions)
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
            valueForeign
        );
    }

    internal static (decimal ValuePln, decimal? ValueForeign) CalculateCurrentValue(RetirementAccount account, IEnumerable<RetirementTransaction> allTransactions)
    {
        var isPlnAccount = string.Equals(account.Currency, "PLN", StringComparison.OrdinalIgnoreCase);
        decimal valuePln = 0;
        decimal valueForeign = 0;
        DateTime? lastSnapshotDate = null;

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
                        lastSnapshotDate = t.Date;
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
