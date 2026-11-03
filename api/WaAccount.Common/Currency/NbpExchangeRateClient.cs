using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;

namespace WaAccount.Common.Currency;

public sealed class NbpExchangeRateClient(HttpClient httpClient, IMemoryCache memoryCache) : INbpExchangeRateClient
{
    internal const string BaseUrl = "https://api.nbp.pl/api/exchangerates/rates/a/";
    private const int MaxLookbackDays = 10;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(60);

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

        var fetchedResult = await FetchRateToPlnAsync(httpClient, code, targetDate, cancellationToken);
        memoryCache.Set(cacheKey, fetchedResult, CacheDuration);
        return fetchedResult;
    }

    private static async Task<NbpExchangeRateResult?> FetchRateToPlnAsync(HttpClient httpClient, string currencyCode, DateTime targetDate, CancellationToken cancellationToken)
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
                    return null;
                }

                var effectiveDate = rate.EffectiveDate.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(rate.EffectiveDate, DateTimeKind.Utc)
                    : rate.EffectiveDate;

                return new NbpExchangeRateResult(payload?.Code ?? currencyCode, rate.Mid, effectiveDate);
            }

            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                return null;
            }

            candidateDate = candidateDate.AddDays(-1);
        }

        return null;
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