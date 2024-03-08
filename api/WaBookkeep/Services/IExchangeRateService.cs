namespace WaBookkeep.Services
{
    public interface IExchangeRateService
    {
        Task<decimal?> TryGetAverageRate(string currency, DateTime date);
        Task<(decimal Rate, DateTime RateDate)> GetLastAverageRateAsync(string currency, DateTime date);
    }
}
