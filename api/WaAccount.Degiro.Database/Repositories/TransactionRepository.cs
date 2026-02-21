using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface ITransactionRepository
{
	/// <summary>
	/// Adds a transaction.
	/// </summary>
	Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns all dividend transactions for the specified user.
	/// </summary>
	Task<List<Transaction>> GetDividendsAsync(string userId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns all fee transactions for the specified user.
	/// </summary>
	Task<List<Transaction>> GetFeesAsync(string userId, CancellationToken cancellationToken = default);
}

public class TransactionRepository(InvestmentsDbContext dbContext) : ITransactionRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
	{
		_dbContext.Transactions.Add(transaction);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return transaction;
	}

	public async Task<List<Transaction>> GetDividendsAsync(string userId, CancellationToken cancellationToken = default)
	{
		return await _dbContext.Transactions
			.AsNoTracking()
			.Include(t => t.Product)
			.Include(t => t.ExchangeRate)
			.Where(t => t.UserId == userId && t.Type == TransactionType.Dividend)
			.OrderByDescending(t => t.TransactionDate)
			.ToListAsync(cancellationToken);
	}

	public async Task<List<Transaction>> GetFeesAsync(string userId, CancellationToken cancellationToken = default)
	{
		return await _dbContext.Transactions
			.AsNoTracking()
			.Include(t => t.Product)
			.Include(t => t.ExchangeRate)
			.Where(t => t.UserId == userId && t.Type == TransactionType.Fee)
			.OrderByDescending(t => t.TransactionDate)
			.ToListAsync(cancellationToken);
	}
}
