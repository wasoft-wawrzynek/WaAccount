using Microsoft.EntityFrameworkCore;
using Npgsql;
using WaAccount.Degiro.Database.Exceptions;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface ITransactionRepository
{
	/// <summary>
	/// Adds a transaction.
	/// </summary>
	Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns import keys that already exist for the specified user.
	/// </summary>
	Task<HashSet<string>> GetExistingImportKeysAsync(string userId, IReadOnlyCollection<string> importKeys, CancellationToken cancellationToken = default);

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
		try
		{
			await _dbContext.SaveChangesAsync(cancellationToken);
			return transaction;
		}
		catch (DbUpdateException exception) when (IsImportKeyUniqueViolation(exception))
		{
			throw new DuplicateTransactionException(transaction.UserId, transaction.ImportKey, exception);
		}
	}

	public async Task<HashSet<string>> GetExistingImportKeysAsync(string userId, IReadOnlyCollection<string> importKeys, CancellationToken cancellationToken = default)
	{
		if (importKeys.Count == 0)
		{
			return [];
		}

		var keys = await _dbContext.Transactions
			.AsNoTracking()
			.Where(t => t.UserId == userId && t.ImportKey != null && importKeys.Contains(t.ImportKey))
			.Select(t => t.ImportKey!)
			.Distinct()
			.ToListAsync(cancellationToken);

		return keys.ToHashSet(StringComparer.Ordinal);
	}

	private static bool IsImportKeyUniqueViolation(DbUpdateException exception)
	{
		if (exception.InnerException is not PostgresException postgresException)
		{
			return false;
		}

		return postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
			string.Equals(postgresException.ConstraintName, "IX_Transactions_UserId_ImportKey", StringComparison.Ordinal);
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
