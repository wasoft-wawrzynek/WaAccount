using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class FxTransactionProcessor(ITransactionRepository transactionRepository) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.FxCredit;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var description = row.Description.ToLowerInvariant();
		var type = description == "fx credit" ? TransactionType.FxCredit : TransactionType.FxWithdrawal;

		var transaction = new Transaction
		{
			UserId = userId,
			Type = type,
			CurrencyCode = currencyCode,
			TransactionDate = row.TransactionDateTime,
			ExecutionDate = row.ExecutionDate,
			Amount = row.ChangeAmount ?? 0,
			FxRate = row.ExchangeRate,
			BalanceAfter = row.BalanceAmount,
			Description = row.Description,
			ExternalId = row.OrderId,
			ImportKey = row.ImportKey
		};

		await transactionRepository.AddAsync(transaction, cancellationToken);
		result.TransactionsImported++;
	}
}
