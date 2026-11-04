using Microsoft.Extensions.Logging;
using WaAccount.Common.Currency;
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

public class AccountBalancePlnValuationService(INbpExchangeRateClient nbpExchangeRateClient, ILogger<AccountBalancePlnValuationService> logger) : IAccountBalancePlnValuationService
{
    private const string PlnCurrencyCode = "PLN";

    public async Task<AccountBalancePlnValuation> BuildAsync(
        IReadOnlyCollection<InvestmentAccount> accounts,
        IReadOnlyDictionary<int, decimal> accountBalances,
        decimal mainBalance,
        CancellationToken cancellationToken = default)
    {
        var approximateBalancePlnByAccountId = accounts.ToDictionary(account => account.Id, _ => (decimal?)null);

        var accountsToConvert = accounts
            .Where(account =>
                account.Kind != InvestmentAccountKind.Loan &&
                !IsPln(account.CurrencyCode))
            .Select(account => new AccountToConvert
            {
                AccountId = account.Id,
                CurrencyCode = NormalizeCurrencyCode(account.CurrencyCode),
                Balance = accountBalances.TryGetValue(account.Id, out var balance) ? balance : 0m,
            })
            .ToList();

        var additionalMainBalance = 0m;
        var accountsByCurrency = accountsToConvert
            .GroupBy(item => item.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var currencyGroup in accountsByCurrency)
        {
            var rate = await TryGetRateAsync(currencyGroup.Key, cancellationToken);
            if (!rate.HasValue)
            {
                continue;
            }

            foreach (var account in currencyGroup)
            {
                var approximatePln = decimal.Round(account.Balance * rate.Value, 2, MidpointRounding.AwayFromZero);
                approximateBalancePlnByAccountId[account.AccountId] = approximatePln;
                additionalMainBalance += approximatePln;
            }
        }

        return new AccountBalancePlnValuation
        {
            AccountBalances = approximateBalancePlnByAccountId,
            MainBalance = mainBalance + additionalMainBalance,
        };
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

    private static bool IsPln(string currencyCode)
    {
        return string.Equals(currencyCode?.Trim(), PlnCurrencyCode, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeCurrencyCode(string currencyCode)
    {
        return currencyCode.Trim().ToUpperInvariant();
    }

    private sealed class AccountToConvert
    {
        public int AccountId { get; init; }

        public string CurrencyCode { get; init; } = string.Empty;

        public decimal Balance { get; init; }
    }
}