namespace WaAccount.Common.Currency;

public sealed record NbpExchangeRateResult(string CurrencyCode, decimal Rate, DateTime EffectiveDate);