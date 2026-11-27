using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Extensions;

namespace WaAccount.Investments.Services;

/// <summary>
/// A user's ledger: account balances, totals and per-operation projections, built by replaying operations in ledger order.
/// </summary>
public class LedgerState
{
    private LedgerState()
    {
    }

    public decimal MainBalance { get; private set; }

    public decimal TotalDeposited { get; private set; }

    public decimal TotalWithdrawn { get; private set; }

    public decimal TotalLoanDisbursed { get; private set; }

    public decimal TotalLoanRepaid { get; private set; }

    public Dictionary<int, decimal> AccountBalances { get; } = [];

    public List<LedgerOperationProjection> Operations { get; } = [];

    /// <summary>
    /// Replays <paramref name="operations"/> in ledger order (date, then id).
    /// Throws <see cref="InvalidOperationException"/> if any ledger rule is broken (e.g. a balance would go negative),
    /// so write handlers also use it to validate the ledger after a change.
    /// </summary>
    /// <param name="accounts">All of the user's accounts, including archived ones.</param>
    public static LedgerState Build(IEnumerable<Operation> operations, IReadOnlyCollection<Account> accounts)
    {
        var accountsById = accounts.ToDictionary(item => item.Id);
        var state = new LedgerState();

        foreach (var operation in operations.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            EnsureWellFormed(operation);

            foreach (var entry in operation.InternalOperationEntries)
            {
                state.ApplyEntry(entry, operation, accountsById);
            }

            var view = OperationEntryViewResolver.Resolve(operation, accountsById);
            state.AccumulateTotals(operation, accountsById);
            state.MainBalance = state.AccountBalances
                .Where(item => accountsById[item.Key] is var account && !account.IsLoan() && account.IsInMainCurrency())
                .Sum(item => item.Value);

            state.Operations.Add(new LedgerOperationProjection
            {
                Operation = operation,
                SourceAccountId = view.SourceAccountId,
                DestinationAccountId = view.DestinationAccountId,
                Amount = view.Amount,
                DestinationAmount = view.DestinationAmount,
                MainBalanceAfter = state.MainBalance,
                LoanBalanceAfter = state.ResolveLoanBalanceAfter(view, accountsById),
                DestinationAccountBalanceAfter = view.DestinationAccountId.HasValue
                    ? state.GetAccountBalance(view.DestinationAccountId.Value)
                    : null
            });
        }

        return state;
    }

    /// <summary>Checks that the operation's entries have the shape its type requires.</summary>
    private static void EnsureWellFormed(Operation operation)
    {
        var entries = operation.InternalOperationEntries;
        var isWellFormed = operation.Type switch
        {
            OperationType.Transfer =>
                entries.Any(item => item.Amount < 0) && entries.Any(item => item.Amount > 0),
            OperationType.ExternalFlow =>
                operation.ExternalOperationEntries.Count == 1 &&
                operation.ExternalOperationEntries.Single().Amount is var externalAmount && externalAmount != 0 &&
                entries.Any(item => Math.Sign(item.Amount) == Math.Sign(externalAmount)),
            OperationType.IncomeCredit or OperationType.LoanInterestAccrual =>
                entries.Count == 1 && entries.Single().Amount > 0,
            OperationType.MarketValuationAdjustment =>
                entries.Count == 1,
            _ => false,
        };

        if (!isWellFormed)
        {
            throw new InvalidOperationException($"Operation {operation.Id} ({operation.Type}) has invalid entries.");
        }
    }

    private void ApplyEntry(InternalOperationEntry entry, Operation operation, IReadOnlyDictionary<int, Account> accountsById)
    {
        if (!accountsById.ContainsKey(entry.AccountId))
        {
            throw new InvalidOperationException($"Operation references account {entry.AccountId}, but this account does not exist.");
        }

        var updated = GetAccountBalance(entry.AccountId) + entry.Amount;
        if (updated < 0)
        {
            throw new InvalidOperationException(
                $"Account {entry.AccountId} balance cannot be negative. Operation {operation.Type} on {operation.Date:yyyy-MM-dd} would break this rule.");
        }

        AccountBalances[entry.AccountId] = updated;
    }

    private void AccumulateTotals(Operation operation, IReadOnlyDictionary<int, Account> accountsById)
    {
        if (operation.Type == OperationType.ExternalFlow)
        {
            var externalAmount = operation.ExternalOperationEntries.Single().Amount;
            if (externalAmount > 0)
            {
                TotalDeposited += externalAmount;
            }
            else
            {
                TotalWithdrawn -= externalAmount;
            }

            return;
        }

        if (operation.Type != OperationType.Transfer)
        {
            return;
        }

        foreach (var entry in operation.InternalOperationEntries.Where(item => accountsById[item.AccountId].IsLoan()))
        {
            if (entry.Amount > 0)
            {
                TotalLoanDisbursed += entry.Amount;
            }
            else if (entry.Amount < 0)
            {
                TotalLoanRepaid -= entry.Amount;
            }
        }
    }

    private decimal? ResolveLoanBalanceAfter(OperationEntryView view, IReadOnlyDictionary<int, Account> accountsById)
    {
        var loanAccountId = new[] { view.SourceAccountId, view.DestinationAccountId }
            .FirstOrDefault(accountId => accountId.HasValue && accountsById[accountId.Value].IsLoan());

        return loanAccountId.HasValue ? GetAccountBalance(loanAccountId.Value) : null;
    }

    private decimal GetAccountBalance(int accountId) => AccountBalances.TryGetValue(accountId, out var value) ? value : 0m;
}

public class LedgerOperationProjection
{
    public Operation Operation { get; set; } = null!;

    public int? SourceAccountId { get; set; }

    public int? DestinationAccountId { get; set; }

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public decimal MainBalanceAfter { get; set; }

    public decimal? LoanBalanceAfter { get; set; }

    /// <summary>
    /// Balance of <see cref="DestinationAccountId"/> right after this operation, in that account's currency.
    /// Null when the operation has no destination account (e.g. a withdrawal).
    /// </summary>
    public decimal? DestinationAccountBalanceAfter { get; set; }
}
