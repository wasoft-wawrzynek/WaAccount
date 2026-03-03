using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public class TransferTransactionProcessor(ITransactionRepository transactionRepository) : ITransactionProcessor
{
	public TransactionType TransactionType => TransactionType.DepositTransfer;

	public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default)
	{
		var currencyCode = row.ChangeCurrency ?? row.BalanceCurrency ?? "EUR";

		var description = row.Description.ToLowerInvariant();
		TransactionType type;

		if (description.Contains("transfer from"))
			type = TransactionType.DepositTransfer;
		else if (description.Contains("transfer to"))
			type = TransactionType.WithdrawalTransfer;
		else if (description.Contains("cash sweep") || description.Contains("flatex euro bankaccount"))
			type = TransactionType.Sweep;
		else
			type = TransactionType.DepositTransfer;

		var transaction = new Transaction
		{
			UserId = userId,
			Type = type,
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
