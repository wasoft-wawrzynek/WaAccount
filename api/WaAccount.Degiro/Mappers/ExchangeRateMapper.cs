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
}
