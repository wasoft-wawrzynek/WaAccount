namespace WaAccount.Common.Currency;

public interface INbpExchangeRateClient
{
    /// <summary>
    /// Returns the NBP mid rate of the currency to PLN for the date, falling back up to 10 days to the last published rate; PLN returns 1. Null when no rate is available or NBP fails.
    /// </summary>
    Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
}