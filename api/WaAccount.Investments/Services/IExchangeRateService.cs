namespace WaAccount.Investments.Services
{
    public interface IExchangeRateService
    {
        Task<decimal?> TryGetAverageRate(string currency, DateOnly date);
        Task<(decimal Rate, DateOnly RateDate)> GetLastAverageRateAsync(string currency, DateOnly date);
    }
}
