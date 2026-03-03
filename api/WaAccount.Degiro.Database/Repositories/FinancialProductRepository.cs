using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IFinancialProductRepository
{
	Task<FinancialProduct?> GetByIsinAsync(string isin, CancellationToken cancellationToken = default);
	Task<FinancialProduct> AddAsync(string isin, string name, CancellationToken cancellationToken = default);
}

public class FinancialProductRepository(InvestmentsDbContext dbContext) : IFinancialProductRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<FinancialProduct?> GetByIsinAsync(string isin, CancellationToken cancellationToken = default)
	{
		var code = isin.Trim().ToUpperInvariant();
		return await _dbContext.FinancialProducts
			.FirstOrDefaultAsync(p => p.Isin == code, cancellationToken);
	}

	public async Task<FinancialProduct> AddAsync(string isin, string name, CancellationToken cancellationToken = default)
	{
		var entity = new FinancialProduct
		{
			Isin = isin.Trim().ToUpperInvariant(),
			Name = name.Trim()
		};

		_dbContext.FinancialProducts.Add(entity);
		await _dbContext.SaveChangesAsync(cancellationToken);

		return entity;
	}
}
