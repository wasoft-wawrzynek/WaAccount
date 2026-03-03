using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class FundConversionTransactionProcessor(IFinancialProductRepository productRepository, ITransactionRepository transactionRepository) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.FundConversionBuy;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		var product = !string.IsNullOrWhiteSpace(row.Isin) ? await productRepository.GetByIsinAsync(row.Isin, cancellationToken) : null;

		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var description = row.Description.ToLowerInvariant();
		var type = description.Contains("zakup") ? TransactionType.FundConversionBuy : TransactionType.FundConversionSell;

		var transaction = new Transaction
		{
			UserId = userId,
			Type = type,
			ProductId = product?.Id,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ImportKey = row.ImportKey
		};

		await transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}
}
