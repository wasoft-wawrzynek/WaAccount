using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace WaAccount.Degiro.Services;

public interface INbpExchangeRateClient
{
    Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
}

public sealed record NbpExchangeRateResult(string CurrencyCode, decimal Rate, DateTime EffectiveDate);

public sealed class NbpExchangeRateClient : INbpExchangeRateClient
{
    private const string BaseUrl = "https://api.nbp.pl/api/exchangerates/rates/a/";
    private const int MaxLookbackDays = 10;

    private readonly HttpClient _httpClient;

    public NbpExchangeRateClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(BaseUrl);

        if (_httpClient.DefaultRequestHeaders.Accept.All(h => h.MediaType != "application/json"))
        {
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }
    }

    public async Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
    {
        if (string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            return new NbpExchangeRateResult("PLN", 1m, new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc));
        }

        var targetDate = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);
        var code = currencyCode.ToUpperInvariant();

        for (var i = 0; i <= MaxLookbackDays; i++)
        {
            var url = $"{code}/{targetDate:yyyy-MM-dd}";
            using var response = await _httpClient.GetAsync(url, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<NbpExchangeRateResponse>(cancellationToken: cancellationToken);
                var rate = payload?.Rates?.FirstOrDefault();

                if (rate == null)
                {
                    return null;
                }

                var effectiveDate = rate.EffectiveDate.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(rate.EffectiveDate, DateTimeKind.Utc) : rate.EffectiveDate;
                return new NbpExchangeRateResult(payload?.Code ?? code, rate.Mid, effectiveDate);
            }

            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                return null;
            }

            targetDate = targetDate.AddDays(-1);
        }

        return null;
    }

    private sealed class NbpExchangeRateResponse
    {
        public string? Code { get; set; }
        public List<NbpExchangeRateItem> Rates { get; set; } = new();
    }

    private sealed class NbpExchangeRateItem
    {
        public DateTime EffectiveDate { get; set; }
        public decimal Mid { get; set; }
    }
}
