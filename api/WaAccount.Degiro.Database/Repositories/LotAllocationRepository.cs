using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface ILotAllocationRepository
{
	/// <summary>
	/// Adds a lot allocation entry.
	/// </summary>
	Task<LotAllocation> AddAsync(LotAllocation allocation, CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns all sale allocations for the specified user with related sale and purchase details.
	/// </summary>
	Task<List<LotAllocation>> GetSalesAllocationsAsync(string userId, CancellationToken cancellationToken = default);
}

public class LotAllocationRepository(InvestmentsDbContext dbContext) : ILotAllocationRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<LotAllocation> AddAsync(LotAllocation allocation, CancellationToken cancellationToken = default)
	{
		_dbContext.LotAllocations.Add(allocation);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return allocation;
	}

	public async Task<List<LotAllocation>> GetSalesAllocationsAsync(string userId, CancellationToken cancellationToken = default)
	{
		return await _dbContext.LotAllocations
			.AsNoTracking()
			.Include(allocation => allocation.SellTransaction)
			.ThenInclude(transaction => transaction.Product)
			.Include(allocation => allocation.SellTransaction)
			.ThenInclude(transaction => transaction.ExchangeRate)
			.Include(allocation => allocation.PurchaseLot)
			.ThenInclude(lot => lot.ExchangeRate)
			.Include(allocation => allocation.SaleExchangeRate)
			.Include(allocation => allocation.CostBasisExchangeRate)
			.Where(allocation => allocation.SellTransaction.UserId == userId && allocation.SellTransaction.Type == TransactionType.Sell)
			.ToListAsync(cancellationToken);
	}
}
