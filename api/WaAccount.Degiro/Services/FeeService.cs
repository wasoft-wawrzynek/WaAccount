using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Services;

public interface IFeeService
{
	/// <summary>
	/// Returns fee history for the specified user.
	/// </summary>
	Task<IReadOnlyList<Fee>> GetFeeHistoryAsync(string userId, CancellationToken cancellationToken = default);
}

public class FeeService : IFeeService
{
	private readonly ITransactionRepository _transactionRepository;

	public FeeService(ITransactionRepository transactionRepository)
	{
		_transactionRepository = transactionRepository;
	}

	public async Task<IReadOnlyList<Fee>> GetFeeHistoryAsync(string userId, CancellationToken cancellationToken = default)
	{
		var transactions = await _transactionRepository.GetFeesAsync(userId, cancellationToken);
		return transactions.Select(MapFee).ToList();
	}

	private static Fee MapFee(Transaction transaction)
	{
		return new Fee
		{
			ProductName = transaction.Product?.Name,
			CurrencyCode = transaction.CurrencyCode,
			TransactionDate = transaction.TransactionDate,
			Amount = transaction.Amount,
			Description = transaction.Description,
			ExchangeRate = MapExchangeRate(transaction.ExchangeRate)
		};
	}

	private static ExchangeRateDetails? MapExchangeRate(ExchangeRate? exchangeRate)
	{
		if (exchangeRate == null)
		{
			return null;
		}

		return new ExchangeRateDetails
		{
			CurrencyCode = exchangeRate.CurrencyCode,
			RateDate = exchangeRate.RateDate,
			PublishDate = exchangeRate.PublishDate,
			Rate = exchangeRate.Rate
		};
	}
}
