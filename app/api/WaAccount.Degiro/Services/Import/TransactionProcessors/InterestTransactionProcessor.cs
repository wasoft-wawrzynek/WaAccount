using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class InterestTransactionProcessor(ITransactionRepository transactionRepository) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.Interest;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var transaction = new Transaction
		{
			UserId = userId,
			Type = TransactionType.Interest,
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
