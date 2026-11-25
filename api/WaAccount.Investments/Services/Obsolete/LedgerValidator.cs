using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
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

    /// <summary>
    /// Applies a write (add/replace <paramref name="simulatedOperation"/>, or remove <paramref name="excludedOperationId"/>
    /// when there is no simulated operation), keeps every other market valuation at its value, and validates the result.
    /// </summary>
    /// <returns>Valuation deltas that must be saved together with the write.</returns>
    internal List<ValuationDeltaUpdate> Validate(LedgerSnapshot snapshot, Operation? simulatedOperation, int? excludedOperationId = null)
    {
        var simulatedOperations = snapshot.ExistingOperations
            .Where(item => !excludedOperationId.HasValue || item.Id != excludedOperationId.Value)
            .Concat(simulatedOperation is null ? [] : [simulatedOperation])
            .ToList();

        var valuationUpdates = MarketValuationRebalancer.Rebalance(
            snapshot.ExistingOperations,
            simulatedOperations,
            writtenOperationId: simulatedOperation?.Id ?? excludedOperationId);

        ledgerService.BuildState(
            MarketValuationRebalancer.Apply(simulatedOperations, valuationUpdates),
            snapshot.AccountKindsById,
            snapshot.AccountCurrenciesById);

        return valuationUpdates;
    }

    internal record LedgerSnapshot(
        IReadOnlyCollection<Operation> ExistingOperations,
        IReadOnlyDictionary<int, AccountType> AccountKindsById,
        IReadOnlyDictionary<int, string> AccountCurrenciesById);
}
