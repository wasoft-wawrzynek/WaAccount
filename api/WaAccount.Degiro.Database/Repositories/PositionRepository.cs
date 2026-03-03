using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IPositionRepository
{
	Task<Position?> GetByUserAndProductAsync(string userId, int productId, CancellationToken cancellationToken = default);
	Task<Position> AddAsync(Position position, CancellationToken cancellationToken = default);
	Task UpdateAsync(Position position, CancellationToken cancellationToken = default);
}

public class PositionRepository(InvestmentsDbContext dbContext) : IPositionRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<Position?> GetByUserAndProductAsync(
		string userId,
		int productId,
		CancellationToken cancellationToken = default)
	{
		return await _dbContext.Positions
			.FirstOrDefaultAsync(p => p.UserId == userId && p.ProductId == productId, cancellationToken);
	}

	public async Task<Position> AddAsync(Position position, CancellationToken cancellationToken = default)
	{
		_dbContext.Positions.Add(position);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return position;
	}

	public async Task UpdateAsync(Position position, CancellationToken cancellationToken = default)
	{
		_dbContext.Positions.Update(position);
		await _dbContext.SaveChangesAsync(cancellationToken);
	}
}
