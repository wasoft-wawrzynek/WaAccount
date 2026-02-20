using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IPurchaseLotRepository
{
	Task<PurchaseLot> AddAsync(PurchaseLot lot, CancellationToken cancellationToken = default);
	Task<List<PurchaseLot>> GetAvailableLotsAsync(string userId, int productId, CancellationToken cancellationToken = default);
	Task UpdateAsync(PurchaseLot lot, CancellationToken cancellationToken = default);
}

public class PurchaseLotRepository(InvestmentsDbContext dbContext) : IPurchaseLotRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<PurchaseLot> AddAsync(PurchaseLot lot, CancellationToken cancellationToken = default)
	{
		_dbContext.PurchaseLots.Add(lot);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return lot;
	}

	public async Task<List<PurchaseLot>> GetAvailableLotsAsync(string userId, int productId, CancellationToken cancellationToken = default)
	{
		return await _dbContext.PurchaseLots
			.Where(pl => pl.UserId == userId
						&& pl.ProductId == productId
						&& pl.QuantityRemaining > 0)
			.OrderBy(pl => pl.PurchaseDate) // FIFO - oldest first
			.ToListAsync(cancellationToken);
	}

	public async Task UpdateAsync(PurchaseLot lot, CancellationToken cancellationToken = default)
	{
		_dbContext.PurchaseLots.Update(lot);
		await _dbContext.SaveChangesAsync(cancellationToken);
	}
}
