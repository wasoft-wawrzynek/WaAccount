using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IPurchaseLotRepository
{
	/// <summary>
	/// Adds a purchase lot.
	/// </summary>
	Task<PurchaseLot> AddAsync(PurchaseLot lot, CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns the user's lots of the product with remaining quantity, oldest first (FIFO).
	/// </summary>
	Task<List<PurchaseLot>> GetAvailableLotsAsync(string userId, int productId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Saves changes to a purchase lot.
	/// </summary>
	Task UpdateAsync(PurchaseLot lot, CancellationToken cancellationToken = default);
}

public class PurchaseLotRepository(DegiroDbContext dbContext) : IPurchaseLotRepository
{
	public async Task<PurchaseLot> AddAsync(PurchaseLot lot, CancellationToken cancellationToken = default)
	{
		dbContext.PurchaseLots.Add(lot);
		await dbContext.SaveChangesAsync(cancellationToken);
		return lot;
	}

	public async Task<List<PurchaseLot>> GetAvailableLotsAsync(string userId, int productId, CancellationToken cancellationToken = default)
	{
		return await dbContext.PurchaseLots
			.Where(pl => pl.UserId == userId
						&& pl.ProductId == productId
						&& pl.QuantityRemaining > 0)
			.OrderBy(pl => pl.PurchaseDate) // FIFO - oldest first
			.ToListAsync(cancellationToken);
	}

	public async Task UpdateAsync(PurchaseLot lot, CancellationToken cancellationToken = default)
	{
		dbContext.PurchaseLots.Update(lot);
		await dbContext.SaveChangesAsync(cancellationToken);
	}
}
