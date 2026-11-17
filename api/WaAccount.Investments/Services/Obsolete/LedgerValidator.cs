using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Services.Obsolete;

/// <summary>
/// Validates that ledger state is valid after applying an operation.
/// </summary>
[Obsolete("This service should not exist. Ledger state should be built in the command handlers.")]
internal sealed class LedgerValidator(IInvestmentsLedgerService ledgerService)
{
    internal LedgerSnapshot CreateSnapshot(IReadOnlyCollection<Operation> existingOperations, IReadOnlyCollection<Account> allAccounts) => new LedgerSnapshot(
            ExistingOperations: existingOperations,
            AccountKindsById: allAccounts.ToDictionary(item => item.Id, item => item.AccountType),
            AccountCurrenciesById: allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode));

    internal decimal CalculateAccountBalanceBefore(
        LedgerSnapshot snapshot,
        DateTime operationDate,
        int operationId,
        int accountId,
        int? excludedOperationId = null)
    {
        var priorOperations = snapshot.ExistingOperations
            .Where(item =>
                (!excludedOperationId.HasValue || item.Id != excludedOperationId.Value) &&
                (item.Date < operationDate || (item.Date == operationDate && item.Id < operationId)))
            .ToList();

        var priorState = ledgerService.BuildState(priorOperations, snapshot.AccountKindsById);
        return priorState.AccountBalances.TryGetValue(accountId, out var value) ? value : 0m;
    }

    internal void Validate(LedgerSnapshot snapshot, Operation simulatedOperation, int? excludedOperationId = null)
    {
        var simulatedOperations = snapshot.ExistingOperations
            .Where(item => !excludedOperationId.HasValue || item.Id != excludedOperationId.Value)
            .Concat([simulatedOperation])
            .ToList();

        ledgerService.BuildState(simulatedOperations, snapshot.AccountKindsById, snapshot.AccountCurrenciesById);
    }

    internal record LedgerSnapshot(
        IReadOnlyCollection<Operation> ExistingOperations,
        IReadOnlyDictionary<int, AccountType> AccountKindsById,
        IReadOnlyDictionary<int, string> AccountCurrenciesById);
}
