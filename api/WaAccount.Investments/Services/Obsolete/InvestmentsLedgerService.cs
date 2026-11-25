using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services.Obsolete;

namespace WaAccount.Investments.Services;

public interface IInvestmentsLedgerService
{
    Task<LedgerState> BuildStateAsync(string userId, CancellationToken cancellationToken = default);

    LedgerState BuildState(
        IEnumerable<Operation> operations,
        IReadOnlyDictionary<int, AccountType> accountKindsById,
        IReadOnlyDictionary<int, string>? accountCurrenciesById = null);
}

[Obsolete("This service should not exist. Ledger state should be built in the command handlers.")]
public class InvestmentsLedgerService(IOperationRepository operationRepository, IAccountRepository accountRepository) : IInvestmentsLedgerService
{
    public async Task<LedgerState> BuildStateAsync(string userId, CancellationToken cancellationToken = default)
    {
        var operations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);
        var accountKindsById = accounts.ToDictionary(item => item.Id, item => item.AccountType);
        var accountCurrenciesById = accounts.ToDictionary(item => item.Id, item => item.CurrencyCode);

        return BuildState(operations, accountKindsById, accountCurrenciesById);
    }

    public LedgerState BuildState(
        IEnumerable<Operation> operations,
        IReadOnlyDictionary<int, AccountType> accountKindsById,
        IReadOnlyDictionary<int, string>? accountCurrenciesById = null)
    {
        var state = new LedgerState();

        foreach (var operation in operations.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            if (operation.InternalOperationEntries.Count == 0)
            {
                throw new InvalidOperationException($"Operation {operation.Id} has no internal entries.");
            }

            foreach (var entry in operation.InternalOperationEntries)
            {
                ApplyEntry(entry, state, operation, accountKindsById);
            }

            var view = OperationEntryViewResolver.Resolve(operation, accountCurrenciesById);
            AccumulateTotals(state, operation, accountKindsById);

            RecalculateAggregates(state, accountKindsById, accountCurrenciesById);

            state.Operations.Add(new LedgerOperationProjection
            {
                Operation = operation,
                SourceAccountId = view.SourceAccountId,
                DestinationAccountId = view.DestinationAccountId,
                Amount = view.Amount,
                DestinationAmount = view.DestinationAmount,
                MainBalanceAfter = state.MainBalance,
                LoanBalanceAfter = ResolveLoanBalanceAfter(view, state, accountKindsById),
                DestinationAccountBalanceAfter = view.DestinationAccountId.HasValue
                    ? GetAccountBalance(state.AccountBalances, view.DestinationAccountId.Value)
                    : null
            });
        }

        return state;
    }

    private static void AccumulateTotals(
        LedgerState state,
        Operation operation,
        IReadOnlyDictionary<int, AccountType> accountKindsById)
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
                state.TotalDeposited += externalEntry.Amount;
            }
            else if (externalEntry.Amount < 0)
            {
                state.TotalWithdrawn += -externalEntry.Amount;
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
                state.TotalLoanDisbursed += internalEntry.Amount;
            }
            else if (internalEntry.Amount < 0)
            {
                state.TotalLoanRepaid += -internalEntry.Amount;
            }
        }
    }

    private static decimal? ResolveLoanBalanceAfter(
        OperationEntryView view,
        LedgerState state,
        IReadOnlyDictionary<int, AccountType> accountKindsById)
    {
        if (view.SourceAccountId.HasValue &&
            accountKindsById.TryGetValue(view.SourceAccountId.Value, out var sourceKind) &&
            sourceKind == AccountType.Loan)
        {
            return GetAccountBalance(state.AccountBalances, view.SourceAccountId.Value);
        }

        if (view.DestinationAccountId.HasValue &&
            accountKindsById.TryGetValue(view.DestinationAccountId.Value, out var destinationKind) &&
            destinationKind == AccountType.Loan)
        {
            return GetAccountBalance(state.AccountBalances, view.DestinationAccountId.Value);
        }

        return null;
    }

    private static void RecalculateAggregates(
        LedgerState state,
        IReadOnlyDictionary<int, AccountType> accountKindsById,
        IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        state.MainBalance = state.AccountBalances
            .Where(item =>
                accountKindsById.TryGetValue(item.Key, out var kind) &&
                kind != AccountType.Loan &&
                IsMainCurrency(item.Key, accountCurrenciesById))
            .Sum(item => item.Value);

        state.LoanBalances = state.AccountBalances
            .Where(item => accountKindsById.TryGetValue(item.Key, out var kind) && kind == AccountType.Loan)
            .ToDictionary(item => item.Key, item => item.Value);

        state.TotalInLoans = state.LoanBalances.Values.Where(value => value > 0).Sum();
    }

    private static bool IsMainCurrency(int accountId, IReadOnlyDictionary<int, string>? accountCurrenciesById) => InvestmentsCurrency.IsMainCurrencyAccount(accountId, accountCurrenciesById);

    private static void ApplyEntry(
        InternalOperationEntry entry,
        LedgerState state,
        Operation operation,
        IReadOnlyDictionary<int, AccountType> accountKindsById)
    {
        EnsureAccountExists(entry.AccountId, accountKindsById);

        var updated = GetAccountBalance(state.AccountBalances, entry.AccountId) + entry.Amount;
        if (updated < 0)
        {
            throw new InvalidOperationException(
                $"Account {entry.AccountId} balance cannot be negative. Operation {operation.Type} on {operation.Date:yyyy-MM-dd} would break this rule.");
        }

        state.AccountBalances[entry.AccountId] = updated;
    }

    private static decimal GetAccountBalance(Dictionary<int, decimal> balances, int accountId) => balances.TryGetValue(accountId, out var value) ? value : 0m;

    private static void EnsureAccountExists(int accountId, IReadOnlyDictionary<int, AccountType> accountKindsById)
    {
        if (!accountKindsById.ContainsKey(accountId))
        {
            throw new InvalidOperationException($"Operation references account {accountId}, but this account does not exist.");
        }
    }
}
