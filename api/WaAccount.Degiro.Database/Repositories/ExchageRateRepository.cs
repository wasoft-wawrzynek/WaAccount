using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IExchangeRateRepository
{
	Task<ExchangeRate?> GetLastBeforeDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
	Task AddRangeAsync(List<ExchangeRate> rates, CancellationToken cancellationToken = default);
}

public class ExchangeRateRepository(InvestmentsDbContext dbContext) : IExchangeRateRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<ExchangeRate?> GetLastBeforeDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
	{
		var code = currencyCode.Trim().ToUpperInvariant();
		var targetDate = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);

		return await _dbContext.ExchangeRates
			.Where(r => r.CurrencyCode == code && r.PublishDate <= targetDate)
			.OrderByDescending(r => r.PublishDate)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task AddRangeAsync(List<ExchangeRate> rates, CancellationToken cancellationToken = default)
	{
		_dbContext.ExchangeRates.AddRange(rates);
		await _dbContext.SaveChangesAsync(cancellationToken);
	}
}
