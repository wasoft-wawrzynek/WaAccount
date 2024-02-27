namespace WaBookkeep.Services
{
    public interface IExchangeRateService
    {
        Task<decimal?> TryGetAverageRate(string currency, DateTime date);
        Task<decimal> GetLastAverageRate(string currency, DateTime date);
    }
}
