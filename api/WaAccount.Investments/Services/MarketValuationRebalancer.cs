using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

/// <summary>
/// A market valuation records the value the user entered, but is stored as a delta from the balance before it.
/// When an operation is created, changed or deleted, every other valuation must keep its resulting value,
/// so its delta is recomputed against the new history. A recomputed delta may be 0.
/// </summary>
public static class MarketValuationRebalancer
{
    /// <param name="before">The user's operations as currently stored.</param>
    /// <param name="after">The user's operations once the write is applied (written operation added/replaced/removed).</param>
    /// <param name="writtenOperationId">
    /// The operation being created/updated/deleted. If it is a valuation, its value comes from the request, not from history.
    /// </param>
    /// <returns>New deltas for valuations whose stored delta no longer matches their value.</returns>
    public static List<ValuationDeltaUpdate> Rebalance(
        IReadOnlyCollection<Operation> before,
        IReadOnlyCollection<Operation> after,
        int? writtenOperationId)
    {
        var valuesToKeep = new Dictionary<int, decimal>();
        Replay(before, (operation, balances, entry) =>
        {
            balances[entry.AccountId] = GetBalance(balances, entry.AccountId) + entry.Amount;
            if (operation.Id != writtenOperationId)
            {
                valuesToKeep[operation.Id] = balances[entry.AccountId];
            }
        });

        var updates = new List<ValuationDeltaUpdate>();
        Replay(after, (operation, balances, entry) =>
        {
            if (!valuesToKeep.TryGetValue(operation.Id, out var value))
            {
                balances[entry.AccountId] = GetBalance(balances, entry.AccountId) + entry.Amount;
                return;
            }

            var delta = value - GetBalance(balances, entry.AccountId);
            balances[entry.AccountId] = value;
            if (delta != entry.Amount)
            {
                updates.Add(new ValuationDeltaUpdate(operation.Id, delta));
            }
        });

        return updates;
    }

    /// <summary>Returns <paramref name="operations"/> with the given valuation deltas applied (as copies; inputs aren't modified).</summary>
    public static List<Operation> Apply(IEnumerable<Operation> operations, IReadOnlyCollection<ValuationDeltaUpdate> updates)
    {
        if (updates.Count == 0)
        {
            return operations.ToList();
        }

        var deltaByOperationId = updates.ToDictionary(item => item.OperationId, item => item.Delta);
        return operations
            .Select(operation => deltaByOperationId.TryGetValue(operation.Id, out var delta)
                ? new Operation
                {
                    Id = operation.Id,
                    UserId = operation.UserId,
                    Type = operation.Type,
                    Date = operation.Date,
                    Description = operation.Description,
                    CreatedAt = operation.CreatedAt,
                    InternalOperationEntries =
                    [
                        new InternalOperationEntry
                        {
                            OperationId = operation.Id,
                            AccountId = GetValuationEntry(operation).AccountId,
                            Amount = delta,
                        }
                    ],
                    ExternalOperationEntries = operation.ExternalOperationEntries,
                }
                : operation)
            .ToList();
    }

    /// <summary>
    /// Walks operations in ledger order. Non-valuation entries are applied directly;
    /// each valuation's single entry is handed to <paramref name="onValuation"/>, which updates the balance itself.
    /// </summary>
    private static void Replay(
        IEnumerable<Operation> operations,
        Action<Operation, Dictionary<int, decimal>, InternalOperationEntry> onValuation)
    {
        var balances = new Dictionary<int, decimal>();
        foreach (var operation in operations.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            if (operation.Type == OperationType.MarketValuationAdjustment)
            {
                onValuation(operation, balances, GetValuationEntry(operation));
                continue;
            }

            foreach (var entry in operation.InternalOperationEntries)
            {
                balances[entry.AccountId] = GetBalance(balances, entry.AccountId) + entry.Amount;
            }
        }
    }

    private static InternalOperationEntry GetValuationEntry(Operation operation) => operation.InternalOperationEntries.Count == 1
        ? operation.InternalOperationEntries.Single()
        : throw new InvalidOperationException($"Market valuation operation {operation.Id} must contain exactly one internal entry.");

    private static decimal GetBalance(Dictionary<int, decimal> balances, int accountId) =>
        balances.TryGetValue(accountId, out var value) ? value : 0m;
}
