using WaAccount.Common.Currency;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;

namespace WaAccount.Degiro.Services;

public interface IExchangeRateService
{
    /// <summary>
    /// Returns the stored exchange rate for the day before the transaction (PIT rule), fetching it from NBP and saving it when missing. Null for PLN; GBX is treated as GBP.
    /// </summary>
    Task<ExchangeRate?> GetTransactionExchangeRateAsync(string currency, DateTime transactionDate, CancellationToken cancellationToken = default);
}

public class ExchangeRateService(INbpExchangeRateClient nbpClient, IExchangeRateRepository exchangeRateRepository) : IExchangeRateService
{
    private const int TransactionDateOffsetDays = -1;
    private readonly Dictionary<(string CurrencyCode, DateTime TargetDate), ExchangeRate?> _rateCache = new();

    public async Task<ExchangeRate?> GetTransactionExchangeRateAsync(string currency, DateTime transactionDate, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
        {
            throw new ArgumentException($"Currency code \"{currency}\" is incorrect.", nameof(currency));
        }

        var code = currency.Trim().ToUpperInvariant();
        if (string.Equals(code, "GBX", StringComparison.OrdinalIgnoreCase))
        {
            code = "GBP";
        }

        if (string.Equals(code, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var targetDate = new DateTime(transactionDate.Year, transactionDate.Month, transactionDate.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(TransactionDateOffsetDays);
        var cacheKey = (code, targetDate);
        if (_rateCache.TryGetValue(cacheKey, out var cachedRate))
        {
            return cachedRate;
        }

        var dbRate = await exchangeRateRepository.GetLastBeforeDateAsync(code, targetDate, cancellationToken);
        if (dbRate?.RateDate == targetDate)
        {
            _rateCache[cacheKey] = dbRate;
            return dbRate;
        }

        var nbpRate = await nbpClient.GetRateToPlnAsync(code, targetDate, cancellationToken);
        if (nbpRate == null)
        {
            throw new InvalidOperationException($"No NBP rate available for {code} on or before {targetDate:yyyy-MM-dd}.");
        }

        await SaveRates(code, targetDate, dbRate?.RateDate, nbpRate.EffectiveDate, nbpRate.Rate, cancellationToken);
        
        // Return the newly saved rate
        var savedRate = await exchangeRateRepository.GetLastBeforeDateAsync(code, targetDate, cancellationToken);
        _rateCache[cacheKey] = savedRate;
        return savedRate;
    }

    private async Task SaveRates(string currencyCode, DateTime targetRate, DateTime? lastDbDate, DateTime publishDate, decimal rate, CancellationToken cancellationToken)
    {
        var ratesToAdd = new List<ExchangeRate>();
        for (var date = targetRate; date >= publishDate; date = date.AddDays(-1))
        {
            if (lastDbDate.HasValue && date <= lastDbDate.Value)
            {
                break;
            }

            ratesToAdd.Add(new ExchangeRate
            {
                CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
                RateDate = date.Kind == DateTimeKind.Utc ? date : DateTime.SpecifyKind(date, DateTimeKind.Utc),
                PublishDate = publishDate.Kind == DateTimeKind.Utc ? publishDate : DateTime.SpecifyKind(publishDate, DateTimeKind.Utc),
                Rate = rate
            });
        }

        if (ratesToAdd.Count > 0)
        {
            await exchangeRateRepository.AddRangeAsync(ratesToAdd, cancellationToken);
        }
    }
}
