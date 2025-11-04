using WaAccount.Investments.Nbp;

namespace WaAccount.Investments.Services;

public class ExchangeRateService : IExchangeRateService
{
    private const int MaxDaysBack = 10;

    private readonly NbpApiClient _ratesClient = new NbpApiClient();

    public async Task<decimal?> TryGetAverageRate(string currency, DateOnly date)
    {
        return currency switch
        {
            "PLN" => (decimal?)1,
            "GBX" => await TryGetAverageRate("GBP", date) * 0.01m,
            _ => await GetNbpRate(currency, date),
        };
    }

    public async Task<(decimal Rate, DateOnly RateDate)> GetLastAverageRateAsync(string currency, DateOnly date)
    {
        for (var i = 0; i < MaxDaysBack; i++)
        {
            var rateDate = date.AddDays(-i);
            var rate = await TryGetAverageRate(currency, rateDate);
            if (rate.HasValue)
            {
                return (rate.Value, rateDate);
            }
        }

        throw new Exception($"Failed to find average day exchange {currency} to PLN rate for {MaxDaysBack} days before {date}");
    }

    private async Task<decimal?> GetNbpRate(string currency, DateOnly date)
    {
        var rateInfo = await _ratesClient.GetDayRate(currency, date);
        if (rateInfo == null || !rateInfo.Rates.Any())
        {
            return null;
        }
        return rateInfo.Rates.First().Mid;
    }
}
