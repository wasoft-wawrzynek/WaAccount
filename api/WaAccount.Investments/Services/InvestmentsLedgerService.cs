using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

public interface IInvestmentsLedgerService
{
    Task<LedgerState> BuildStateAsync(string userId, CancellationToken cancellationToken = default);

    LedgerState BuildState(
        IEnumerable<InvestmentOperation> operations,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById,
        IReadOnlyDictionary<int, string>? accountCurrenciesById = null);
}

public class InvestmentsLedgerService(IInvestmentOperationRepository operationRepository, IInvestmentAccountRepository accountRepository) : IInvestmentsLedgerService
{
    private const string MainCurrencyCode = "PLN";

    public async Task<LedgerState> BuildStateAsync(string userId, CancellationToken cancellationToken = default)
    {
        var operations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(userId, includeArchived: true, cancellationToken);
        var accountKindsById = accounts.ToDictionary(item => item.Id, item => item.Kind);
        var accountCurrenciesById = accounts.ToDictionary(item => item.Id, item => item.CurrencyCode);

        return BuildState(operations, accountKindsById, accountCurrenciesById);
    }

    public LedgerState BuildState(
        IEnumerable<InvestmentOperation> operations,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById,
        IReadOnlyDictionary<int, string>? accountCurrenciesById = null)
    {
        var state = new LedgerState();

        foreach (var operation in operations.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            switch (operation.Type)
            {
                case InvestmentOperationType.Deposit:
                    EnsureDestinationAccountId(operation);
                    Credit(operation.DestinationAccountId!.Value, operation.Amount, state, accountKindsById);
                    state.TotalDeposited += operation.Amount;
                    break;
                case InvestmentOperationType.Withdrawal:
                    EnsureSourceAccountId(operation);
                    Debit(operation.SourceAccountId!.Value, operation.Amount, state, operation, accountKindsById);
                    state.TotalWithdrawn += operation.Amount;
                    break;
                case InvestmentOperationType.LoanDisbursement:
                    EnsureSourceAccountId(operation);
                    EnsureDestinationAccountId(operation);
                    Debit(operation.SourceAccountId!.Value, operation.Amount, state, operation, accountKindsById);
                    Credit(operation.DestinationAccountId!.Value, operation.Amount, state, accountKindsById);
                    state.TotalLoanDisbursed += operation.Amount;
                    break;
                case InvestmentOperationType.LoanRepayment:
                    EnsureSourceAccountId(operation);
                    EnsureDestinationAccountId(operation);
                    Debit(operation.SourceAccountId!.Value, operation.Amount, state, operation, accountKindsById);
                    Credit(operation.DestinationAccountId!.Value, operation.Amount, state, accountKindsById);
                    state.TotalLoanRepaid += operation.Amount;
                    break;
                case InvestmentOperationType.LoanInterestAccrual:
                    EnsureDestinationAccountId(operation);
                    Credit(operation.DestinationAccountId!.Value, operation.Amount, state, accountKindsById);
                    break;
                case InvestmentOperationType.IncomeCredit:
                    EnsureDestinationAccountId(operation);
                    Credit(operation.DestinationAccountId!.Value, operation.Amount, state, accountKindsById);
                    break;
                case InvestmentOperationType.MarketValuationAdjustment:
                    EnsureDestinationAccountId(operation);
                    ApplySignedDelta(operation.DestinationAccountId!.Value, operation.Amount, state, operation, accountKindsById);
                    break;
                case InvestmentOperationType.Transfer:
                    EnsureSourceAccountId(operation);
                    EnsureDestinationAccountId(operation);
                    Debit(operation.SourceAccountId!.Value, operation.Amount, state, operation, accountKindsById);
                    Credit(
                        operation.DestinationAccountId!.Value,
                        operation.DestinationAmount ?? operation.Amount,
                        state,
                        accountKindsById);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported operation type '{operation.Type}'.");
            }

            RecalculateAggregates(state, accountKindsById, accountCurrenciesById);

            state.Operations.Add(new LedgerOperationProjection
            {
                Operation = operation,
                MainBalanceAfter = state.MainBalance,
                SourceAccountBalanceAfter = operation.SourceAccountId.HasValue
                    ? GetAccountBalance(state.AccountBalances, operation.SourceAccountId.Value)
                    : null,
                DestinationAccountBalanceAfter = operation.DestinationAccountId.HasValue
                    ? GetAccountBalance(state.AccountBalances, operation.DestinationAccountId.Value)
                    : null,
                LoanBalanceAfter = ResolveLoanBalanceAfter(operation, state, accountKindsById)
            });
        }

        return state;
    }

    private static decimal? ResolveLoanBalanceAfter(
        InvestmentOperation operation,
        LedgerState state,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById)
    {
        if (operation.SourceAccountId.HasValue &&
            accountKindsById.TryGetValue(operation.SourceAccountId.Value, out var sourceKind) &&
            sourceKind == InvestmentAccountKind.Loan)
        {
            return GetAccountBalance(state.AccountBalances, operation.SourceAccountId.Value);
        }

        if (operation.DestinationAccountId.HasValue &&
            accountKindsById.TryGetValue(operation.DestinationAccountId.Value, out var destinationKind) &&
            destinationKind == InvestmentAccountKind.Loan)
        {
            return GetAccountBalance(state.AccountBalances, operation.DestinationAccountId.Value);
        }

        return null;
    }

    private static void RecalculateAggregates(
        LedgerState state,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById,
        IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        state.MainBalance = state.AccountBalances
            .Where(item =>
                accountKindsById.TryGetValue(item.Key, out var kind) &&
                kind != InvestmentAccountKind.Loan &&
                IsMainCurrency(item.Key, accountCurrenciesById))
            .Sum(item => item.Value);

        state.LoanBalances = state.AccountBalances
            .Where(item => accountKindsById.TryGetValue(item.Key, out var kind) && kind == InvestmentAccountKind.Loan)
            .ToDictionary(item => item.Key, item => item.Value);

        state.TotalInLoans = state.LoanBalances.Values.Where(value => value > 0).Sum();
    }

    private static bool IsMainCurrency(int accountId, IReadOnlyDictionary<int, string>? accountCurrenciesById)
    {
        if (accountCurrenciesById is null || !accountCurrenciesById.TryGetValue(accountId, out var currencyCode))
        {
            return true;
        }

        return string.Equals(currencyCode?.Trim(), MainCurrencyCode, StringComparison.OrdinalIgnoreCase);
    }

    private static void Credit(int accountId, decimal amount, LedgerState state, IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById)
    {
        EnsureAccountExists(accountId, accountKindsById);
        state.AccountBalances[accountId] = GetAccountBalance(state.AccountBalances, accountId) + amount;
    }

    private static void ApplySignedDelta(
        int accountId,
        decimal delta,
        LedgerState state,
        InvestmentOperation operation,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById)
    {
        if (delta > 0)
        {
            Credit(accountId, delta, state, accountKindsById);
            return;
        }

        if (delta < 0)
        {
            Debit(accountId, -delta, state, operation, accountKindsById);
            return;
        }

        throw new InvalidOperationException("Market valuation adjustment delta cannot be zero.");
    }

    private static void Debit(
        int accountId,
        decimal amount,
        LedgerState state,
        InvestmentOperation operation,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById)
    {
        EnsureAccountExists(accountId, accountKindsById);
        var updated = GetAccountBalance(state.AccountBalances, accountId) - amount;
        if (updated < 0)
        {
            throw new InvalidOperationException(
                $"Account {accountId} balance cannot be negative. Operation {operation.Type} on {operation.Date:yyyy-MM-dd} would break this rule.");
        }

        state.AccountBalances[accountId] = updated;
    }

    private static decimal GetAccountBalance(Dictionary<int, decimal> balances, int accountId)
    {
        return balances.TryGetValue(accountId, out var value) ? value : 0m;
    }

    private static void EnsureAccountExists(int accountId, IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById)
    {
        if (!accountKindsById.ContainsKey(accountId))
        {
            throw new InvalidOperationException($"Operation references account {accountId}, but this account does not exist.");
        }
    }

    private static void EnsureSourceAccountId(InvestmentOperation operation)
    {
        if (!operation.SourceAccountId.HasValue)
        {
            throw new InvalidOperationException($"SourceAccountId is required for operation type '{operation.Type}'.");
        }
    }

    private static void EnsureDestinationAccountId(InvestmentOperation operation)
    {
        if (!operation.DestinationAccountId.HasValue)
        {
            throw new InvalidOperationException($"DestinationAccountId is required for operation type '{operation.Type}'.");
        }
    }
}
