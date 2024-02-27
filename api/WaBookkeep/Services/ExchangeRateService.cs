using WaBookkeep.Nbp;

namespace WaBookkeep.Services;

public class ExchangeRateService : IExchangeRateService
{
    private const int MaxDaysBack = 10;

    private readonly NbpApiClient _ratesClient = new NbpApiClient();

    public async Task<decimal?> TryGetAverageRate(string currency, DateTime date)
    {
        var rateInfo = await _ratesClient.GetDayRate(currency, date);
        if (rateInfo == null || !rateInfo.Rates.Any())
        {
            return null;
        }
        return rateInfo.Rates.First().Mid;
    }

    public async Task<decimal> GetLastAverageRate(string currency, DateTime date)
    {
        for (var i = 0; i < MaxDaysBack; i++)
        {
            var rate = await TryGetAverageRate(currency, date.Date.AddDays(-i));
            if (rate.HasValue)
            {
                return rate.Value;
            }
        }

        throw new Exception($"Failed to find average day exchange {currency} to PLN rate for {MaxDaysBack} days before {date}");
    }
}
