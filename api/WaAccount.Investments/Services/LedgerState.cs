using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Helpers;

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
        var accountKindsById = accounts.ToDictionary(item => item.Id, item => item.AccountType);
        var accountCurrenciesById = accounts.ToDictionary(item => item.Id, item => item.CurrencyCode);
        var state = new LedgerState();

        foreach (var operation in operations.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            if (operation.InternalOperationEntries.Count == 0)
            {
                throw new InvalidOperationException($"Operation {operation.Id} has no internal entries.");
            }

            foreach (var entry in operation.InternalOperationEntries)
            {
                state.ApplyEntry(entry, operation, accountKindsById);
            }

            var view = OperationEntryViewResolver.Resolve(operation, accountCurrenciesById);
            state.AccumulateTotals(operation, accountKindsById);
            state.MainBalance = state.CalculateMainBalance(accountKindsById, accountCurrenciesById);

            state.Operations.Add(new LedgerOperationProjection
            {
                Operation = operation,
                SourceAccountId = view.SourceAccountId,
                DestinationAccountId = view.DestinationAccountId,
                Amount = view.Amount,
                DestinationAmount = view.DestinationAmount,
                MainBalanceAfter = state.MainBalance,
                LoanBalanceAfter = state.ResolveLoanBalanceAfter(view, accountKindsById),
                DestinationAccountBalanceAfter = view.DestinationAccountId.HasValue
                    ? state.GetAccountBalance(view.DestinationAccountId.Value)
                    : null
            });
        }

        return state;
    }

    private void AccumulateTotals(Operation operation, IReadOnlyDictionary<int, AccountType> accountKindsById)
    {
        if (operation.Type == OperationType.ExternalFlow)
        {
            if (operation.ExternalOperationEntries.Count != 1)
            {
                throw new InvalidOperationException($"External-flow operation {operation.Id} must contain exactly one external entry.");
            }

            var externalEntry = operation.ExternalOperationEntries.Single();
            if (externalEntry.Amount > 0)
            {
                TotalDeposited += externalEntry.Amount;
            }
            else if (externalEntry.Amount < 0)
            {
                TotalWithdrawn += -externalEntry.Amount;
            }

            return;
        }

        if (operation.Type != OperationType.Transfer)
        {
            return;
        }

        foreach (var internalEntry in operation.InternalOperationEntries)
        {
            if (!accountKindsById.TryGetValue(internalEntry.AccountId, out var accountKind) || accountKind != AccountType.Loan)
            {
                continue;
            }

            if (internalEntry.Amount > 0)
            {
                TotalLoanDisbursed += internalEntry.Amount;
            }
            else if (internalEntry.Amount < 0)
            {
                TotalLoanRepaid += -internalEntry.Amount;
            }
        }
    }

    private decimal? ResolveLoanBalanceAfter(OperationEntryView view, IReadOnlyDictionary<int, AccountType> accountKindsById)
    {
        if (view.SourceAccountId.HasValue &&
            accountKindsById.TryGetValue(view.SourceAccountId.Value, out var sourceKind) &&
            sourceKind == AccountType.Loan)
        {
            return GetAccountBalance(view.SourceAccountId.Value);
        }

        if (view.DestinationAccountId.HasValue &&
            accountKindsById.TryGetValue(view.DestinationAccountId.Value, out var destinationKind) &&
            destinationKind == AccountType.Loan)
        {
            return GetAccountBalance(view.DestinationAccountId.Value);
        }

        return null;
    }

    private decimal CalculateMainBalance(
        IReadOnlyDictionary<int, AccountType> accountKindsById,
        IReadOnlyDictionary<int, string> accountCurrenciesById) => AccountBalances
            .Where(item =>
                accountKindsById.TryGetValue(item.Key, out var kind) &&
                kind != AccountType.Loan &&
                InvestmentsCurrency.IsMainCurrencyAccount(item.Key, accountCurrenciesById))
            .Sum(item => item.Value);

    private void ApplyEntry(InternalOperationEntry entry, Operation operation, IReadOnlyDictionary<int, AccountType> accountKindsById)
    {
        if (!accountKindsById.ContainsKey(entry.AccountId))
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
