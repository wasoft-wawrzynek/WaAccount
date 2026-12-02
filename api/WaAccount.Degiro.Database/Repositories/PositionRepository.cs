using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IPositionRepository
{
	/// <summary>
	/// Returns the user's position in the product, or null.
	/// </summary>
	Task<Position?> GetByUserAndProductAsync(string userId, int productId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Adds a position.
	/// </summary>
	Task<Position> AddAsync(Position position, CancellationToken cancellationToken = default);

	/// <summary>
	/// Saves changes to a position.
	/// </summary>
	Task UpdateAsync(Position position, CancellationToken cancellationToken = default);
}

public class PositionRepository(DegiroDbContext dbContext) : IPositionRepository
{
	public async Task<Position?> GetByUserAndProductAsync(string userId, int productId, CancellationToken cancellationToken = default)
	{
		return await dbContext.Positions
			.FirstOrDefaultAsync(p => p.UserId == userId && p.ProductId == productId, cancellationToken);
	}

	public async Task<Position> AddAsync(Position position, CancellationToken cancellationToken = default)
	{
		dbContext.Positions.Add(position);
		await dbContext.SaveChangesAsync(cancellationToken);
		return position;
	}

	public async Task UpdateAsync(Position position, CancellationToken cancellationToken = default)
	{
		dbContext.Positions.Update(position);
		await dbContext.SaveChangesAsync(cancellationToken);
	}
}
