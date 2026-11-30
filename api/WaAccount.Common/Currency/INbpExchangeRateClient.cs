namespace WaAccount.Common.Currency;

public interface INbpExchangeRateClient
{
    Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
}