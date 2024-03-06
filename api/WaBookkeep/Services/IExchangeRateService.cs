namespace WaBookkeep.Services
{
    public interface IExchangeRateService
    {
        Task<decimal?> TryGetAverageRate(string currency, DateTime date);
        Task<(decimal Rate, DateTime RateDate)> GetLastAverageRate(string currency, DateTime date);
    }
}
