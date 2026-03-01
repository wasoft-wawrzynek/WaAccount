using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class DividendTransactionProcessor(IFinancialProductRepository productRepository, ITransactionRepository transactionRepository, IExchangeRateService exchangeRateService) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.Dividend;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		var product = !string.IsNullOrWhiteSpace(row.Isin) ? await productRepository.GetByIsinAsync(row.Isin, cancellationToken) : null;
		var rateReferenceDate = row.TransactionDateTime;

		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		int? exchangeRateId = null;
		if (!string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
		{
			var exchangeRate = await exchangeRateService.GetTransactionExchangeRateAsync(currencyCode, rateReferenceDate, cancellationToken);
			if (exchangeRate == null)
			{
				result.Errors.Add($"Row {row.RowIndex}: Could not obtain exchange rate for {currencyCode} on {rateReferenceDate:yyyy-MM-dd}");
				return;
			}
			exchangeRateId = exchangeRate.Id;
		}

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Dividend,
			ProductId = product?.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ImportKey = row.ImportKey,
			ExchangeRateId = exchangeRateId
		};

		await transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}
}
