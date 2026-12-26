using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;

namespace WaAccount.Common.Currency;

public interface INbpExchangeRateClient
{
    /// <summary>
    /// Returns the NBP mid rate of the currency to PLN for the date, falling back up to 10 days to the last published rate; PLN returns 1. Null when no rate is available or NBP fails.
    /// </summary>
    Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
}

public sealed class NbpExchangeRateClient(HttpClient httpClient, IMemoryCache memoryCache) : INbpExchangeRateClient
{
    internal const string BaseUrl = "https://api.nbp.pl/api/exchangerates/rates/a/";
    private const int MaxLookbackDays = 10;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(60);

    // NBP errors (429/5xx/empty payload) are cached briefly so an outage doesn't hammer the API but recovers quickly.
    private static readonly TimeSpan TransientFailureCacheDuration = TimeSpan.FromMinutes(1);

    public async Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
    {
        var code = NormalizeCurrencyCode(currencyCode);
        var targetDate = ToUtcDate(date);

        if (string.Equals(code, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            return new NbpExchangeRateResult("PLN", 1m, targetDate);
        }

        var cacheKey = $"nbp:{code}:{targetDate:yyyy-MM-dd}";
        if (memoryCache.TryGetValue(cacheKey, out NbpExchangeRateResult? cachedResult))
        {
            return cachedResult;
        }

        var (fetchedResult, isTransientFailure) = await FetchRateToPlnAsync(httpClient, code, targetDate, cancellationToken);
        memoryCache.Set(cacheKey, fetchedResult, isTransientFailure ? TransientFailureCacheDuration : CacheDuration);
        return fetchedResult;
    }

    /// <returns>
    /// The rate; or null with IsTransientFailure = true when NBP failed (worth retrying soon);
    /// or null with IsTransientFailure = false when NBP has no rate within the lookback window.
    /// </returns>
    private static async Task<(NbpExchangeRateResult? Result, bool IsTransientFailure)> FetchRateToPlnAsync(HttpClient httpClient, string currencyCode, DateTime targetDate, CancellationToken cancellationToken)
    {
        var candidateDate = targetDate;

        for (var i = 0; i <= MaxLookbackDays; i++)
        {
            var url = $"{currencyCode}/{candidateDate:yyyy-MM-dd}";
            using var response = await httpClient.GetAsync(url, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<NbpExchangeRateResponse>(cancellationToken: cancellationToken);
                var rate = payload?.Rates?.FirstOrDefault();
                if (rate is null)
                {
                    return (null, true);
                }

                var effectiveDate = rate.EffectiveDate.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(rate.EffectiveDate, DateTimeKind.Utc)
                    : rate.EffectiveDate;

                return (new NbpExchangeRateResult(payload?.Code ?? currencyCode, rate.Mid, effectiveDate), false);
            }

            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                return (null, true);
            }

            candidateDate = candidateDate.AddDays(-1);
        }

        return (null, false);
    }

    private static string NormalizeCurrencyCode(string currencyCode)
    {
        var normalized = currencyCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized.Length != 3)
        {
            throw new ArgumentException($"Currency code \"{currencyCode}\" is incorrect.", nameof(currencyCode));
        }

        return normalized;
    }

    private static DateTime ToUtcDate(DateTime value)
    {
        return new DateTime(value.Year, value.Month, value.Day, 0, 0, 0, DateTimeKind.Utc);
    }

    private sealed class NbpExchangeRateResponse
    {
        public string? Code { get; set; }

        public List<NbpExchangeRateItem> Rates { get; set; } = [];
    }

    private sealed class NbpExchangeRateItem
    {
        public DateTime EffectiveDate { get; set; }

        public decimal Mid { get; set; }
    }
}