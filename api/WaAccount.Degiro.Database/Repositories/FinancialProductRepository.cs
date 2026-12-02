using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IFinancialProductRepository
{
	/// <summary>
	/// Returns the product with the ISIN (case-insensitive), or null.
	/// </summary>
	Task<FinancialProduct?> GetByIsinAsync(string isin, CancellationToken cancellationToken = default);

	/// <summary>
	/// Adds a product with the normalized ISIN and name.
	/// </summary>
	Task<FinancialProduct> AddAsync(string isin, string name, CancellationToken cancellationToken = default);
}

public class FinancialProductRepository(DegiroDbContext dbContext) : IFinancialProductRepository
{
	public async Task<FinancialProduct?> GetByIsinAsync(string isin, CancellationToken cancellationToken = default)
	{
		var code = isin.Trim().ToUpperInvariant();
		return await dbContext.FinancialProducts
			.FirstOrDefaultAsync(p => p.Isin == code, cancellationToken);
	}

	public async Task<FinancialProduct> AddAsync(string isin, string name, CancellationToken cancellationToken = default)
	{
		var entity = new FinancialProduct
		{
			Isin = isin.Trim().ToUpperInvariant(),
			Name = name.Trim()
		};

		dbContext.FinancialProducts.Add(entity);
		await dbContext.SaveChangesAsync(cancellationToken);

		return entity;
	}
}
