using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface ITransactionRepository
{
	Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken = default);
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
}
