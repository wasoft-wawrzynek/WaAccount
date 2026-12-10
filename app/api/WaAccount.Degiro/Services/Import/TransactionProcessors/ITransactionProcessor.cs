using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Import;

namespace WaAccount.Degiro.Services.TransactionProcessors;

public interface ITransactionProcessor
{
	TransactionType TransactionType { get; }

	/// <summary>
	/// Applies one CSV row of this processor's transaction type for the user and records the outcome in the import result.
	/// </summary>
	Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken = default);
}
