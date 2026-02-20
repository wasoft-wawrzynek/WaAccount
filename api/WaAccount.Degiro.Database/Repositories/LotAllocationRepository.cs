using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface ILotAllocationRepository
{
	Task<LotAllocation> AddAsync(LotAllocation allocation, CancellationToken cancellationToken = default);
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
}
