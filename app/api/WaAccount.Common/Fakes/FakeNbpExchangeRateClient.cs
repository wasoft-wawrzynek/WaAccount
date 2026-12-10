using WaAccount.Common.Currency;

namespace WaAccount.Common.Fakes;

/// <summary>
/// Deterministic NBP rates for local runs: a base rate per currency plus 0.01 × (day of year mod 10), so different dates give different rates.
/// </summary>
public class FakeNbpExchangeRateClient : INbpExchangeRateClient
{
    private static readonly Dictionary<string, decimal> BaseRates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USD"] = 3.90m,
        ["EUR"] = 4.25m,
        ["GBP"] = 4.95m,
        ["CHF"] = 4.50m,
        ["CAD"] = 2.85m,
        ["DKK"] = 0.57m,
        ["SEK"] = 0.37m,
        ["NOK"] = 0.36m
    };

    public Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
    {
        var code = currencyCode.ToUpperInvariant();
        if (code == "PLN")
        {
            return Task.FromResult<NbpExchangeRateResult?>(new NbpExchangeRateResult(code, 1m, date.Date));
        }

        if (!BaseRates.TryGetValue(code, out var baseRate))
        {
            return Task.FromResult<NbpExchangeRateResult?>(null);
        }

        var rate = baseRate + 0.01m * (date.DayOfYear % 10);
        return Task.FromResult<NbpExchangeRateResult?>(new NbpExchangeRateResult(code, rate, date.Date));
    }
}
