using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Mappers;

namespace WaAccount.Degiro.Services;

public interface IDividendService
{
	/// <summary>
	/// Returns dividend history for the specified user.
	/// </summary>
	Task<IReadOnlyList<Dividend>> GetDividendHistoryAsync(string userId, CancellationToken cancellationToken = default);
}

public class DividendService : IDividendService
{
	private readonly ITransactionRepository _transactionRepository;

	public DividendService(ITransactionRepository transactionRepository)
	{
		_transactionRepository = transactionRepository;
	}

	public async Task<IReadOnlyList<Dividend>> GetDividendHistoryAsync(string userId, CancellationToken cancellationToken = default)
	{
		var transactions = await _transactionRepository.GetDividendsAsync(userId, cancellationToken);
		return transactions.Select(MapDividend).ToList();
	}

	private static Dividend MapDividend(Transaction transaction)
	{
		return new Dividend
		{
			ProductName = transaction.Product?.Name,
			ProductIsin = transaction.Product?.Isin,
			CurrencyCode = transaction.CurrencyCode,
			TransactionDate = transaction.TransactionDate,
			Amount = transaction.Amount,
			Description = transaction.Description,
			ExchangeRate = transaction.ExchangeRate.ToDetails()
		};
	}
}
