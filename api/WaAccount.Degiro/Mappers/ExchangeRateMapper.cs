using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Mappers;

public static class ExchangeRateMapper
{
	public static ExchangeRateDetails? ToDetails(this ExchangeRate? exchangeRate)
	{
		if (exchangeRate == null)
		{
			return null;
		}

		return new ExchangeRateDetails
		{
			CurrencyCode = exchangeRate.CurrencyCode,
			RateDate = exchangeRate.RateDate,
			PublishDate = exchangeRate.PublishDate,
			Rate = exchangeRate.Rate
		};
	}

	public static ExchangeRateDetails? ToDetailsOrPlnFallback(this ExchangeRate? exchangeRate, string currencyCode, DateTime referenceDate)
	{
		if (exchangeRate != null)
		{
			return exchangeRate.ToDetails();
		}

		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}

		var normalizedReferenceDate = new DateTime(referenceDate.Year, referenceDate.Month, referenceDate.Day, 0, 0, 0, DateTimeKind.Utc);

		return new ExchangeRateDetails
		{
			CurrencyCode = "PLN",
			RateDate = normalizedReferenceDate,
			PublishDate = normalizedReferenceDate,
			Rate = 1m
		};
	}
}
