using Microsoft.Extensions.Logging;
using WaAccount.Common.Currency;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Extensions;
using WaAccount.Investments.Helpers;

namespace WaAccount.Investments.Services;

public interface IAccountBalancePlnValuationService
{
    /// <summary>
    /// Estimates the PLN value of each foreign-currency, non-loan account's balance using today's NBP rate.
    /// The result has an entry for every account; it is null for PLN accounts, loans and currencies without a rate.
    /// </summary>
    Task<Dictionary<int, decimal?>> GetApproximatePlnBalancesAsync(
        IReadOnlyCollection<Account> accounts,
        IReadOnlyDictionary<int, decimal> accountBalances,
        CancellationToken cancellationToken = default);
}

public class AccountBalancePlnValuationService(INbpExchangeRateClient nbpExchangeRateClient, ILogger<AccountBalancePlnValuationService> logger) : IAccountBalancePlnValuationService
{
    public async Task<Dictionary<int, decimal?>> GetApproximatePlnBalancesAsync(
        IReadOnlyCollection<Account> accounts,
        IReadOnlyDictionary<int, decimal> accountBalances,
        CancellationToken cancellationToken = default)
    {
        var approximatePlnBalances = accounts.ToDictionary(account => account.Id, _ => (decimal?)null);

        var accountsByCurrency = accounts
            .Where(account => !account.IsLoan() && !account.IsInMainCurrency())
            .GroupBy(account => CurrencyHelper.NormalizeCurrencyCode(account.CurrencyCode), StringComparer.OrdinalIgnoreCase);

        foreach (var currencyGroup in accountsByCurrency)
        {
            var rate = await TryGetRateAsync(currencyGroup.Key, cancellationToken);
            if (!rate.HasValue)
            {
                continue;
            }

            foreach (var account in currencyGroup)
            {
                var balance = accountBalances.TryGetValue(account.Id, out var value) ? value : 0m;
                approximatePlnBalances[account.Id] = decimal.Round(balance * rate.Value, 2, MidpointRounding.AwayFromZero);
            }
        }

        return approximatePlnBalances;
    }

    private async Task<decimal?> TryGetRateAsync(string currencyCode, CancellationToken cancellationToken)
    {
        try
        {
            var rateResult = await nbpExchangeRateClient.GetRateToPlnAsync(currencyCode, DateTime.UtcNow, cancellationToken);
            if (rateResult is null)
            {
                logger.LogWarning("NBP rate is unavailable for currency {CurrencyCode}. Skipping PLN estimation.", currencyCode);
                return null;
            }

            return rateResult.Rate;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "NBP rate retrieval failed for currency {CurrencyCode}. Skipping PLN estimation.", currencyCode);
            return null;
        }
    }
}
