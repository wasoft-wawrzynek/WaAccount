using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public interface ITransactionProcessor
{
	TransactionType TransactionType { get; }
	Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default);
}
