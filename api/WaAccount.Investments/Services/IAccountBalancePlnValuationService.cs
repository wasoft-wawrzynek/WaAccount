using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Services;

public interface IAccountBalancePlnValuationService
{
    Task<AccountBalancePlnValuation> BuildAsync(
        IReadOnlyCollection<InvestmentAccount> accounts,
        IReadOnlyDictionary<int, decimal> accountBalances,
        decimal mainBalance,
        CancellationToken cancellationToken = default);
}