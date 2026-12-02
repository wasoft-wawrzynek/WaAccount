using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IExchangeRateRepository
{
	/// <summary>
	/// Returns the latest stored rate of the currency on or before the date.
	/// </summary>
	Task<ExchangeRate?> GetLastBeforeDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);

	/// <summary>
	/// Adds the exchange rates and saves them.
	/// </summary>
	Task AddRangeAsync(List<ExchangeRate> rates, CancellationToken cancellationToken = default);
}

public class ExchangeRateRepository(DegiroDbContext dbContext) : IExchangeRateRepository
{
	public async Task<ExchangeRate?> GetLastBeforeDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
	{
		var code = currencyCode.Trim().ToUpperInvariant();
		var targetDate = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);

		return await dbContext.ExchangeRates
			.Where(r => r.CurrencyCode == code && r.RateDate <= targetDate)
			.OrderByDescending(r => r.RateDate)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task AddRangeAsync(List<ExchangeRate> rates, CancellationToken cancellationToken = default)
	{
		dbContext.ExchangeRates.AddRange(rates);
		await dbContext.SaveChangesAsync(cancellationToken);
	}
}
