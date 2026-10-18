using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Services;

public interface IInvestmentsLedgerService
{
    Task<LedgerState> BuildStateAsync(string userId, CancellationToken cancellationToken = default);

    LedgerState BuildState(IEnumerable<InvestmentOperation> operations);
}

public class InvestmentsLedgerService(IInvestmentOperationRepository operationRepository) : IInvestmentsLedgerService
{
    public async Task<LedgerState> BuildStateAsync(string userId, CancellationToken cancellationToken = default)
    {
        var operations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);
        return BuildState(operations);
    }

    public LedgerState BuildState(IEnumerable<InvestmentOperation> operations)
    {
        var state = new LedgerState();

        foreach (var operation in operations.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            switch (operation.Type)
            {
                case InvestmentOperationType.Deposit:
                    state.MainBalance += operation.Amount;
                    state.TotalDeposited += operation.Amount;
                    break;
                case InvestmentOperationType.Withdrawal:
                    state.MainBalance -= operation.Amount;
                    state.TotalWithdrawn += operation.Amount;
                    EnsureMainBalanceNonNegative(state.MainBalance, operation);
                    break;
                case InvestmentOperationType.LoanDisbursement:
                    EnsureLoanId(operation);
                    state.MainBalance -= operation.Amount;
                    EnsureMainBalanceNonNegative(state.MainBalance, operation);
                    state.LoanBalances[operation.LoanId!.Value] = GetLoanBalance(state.LoanBalances, operation.LoanId.Value) + operation.Amount;
                    state.TotalLoanDisbursed += operation.Amount;
                    break;
                case InvestmentOperationType.LoanRepayment:
                    EnsureLoanId(operation);
                    var balanceBeforeRepayment = GetLoanBalance(state.LoanBalances, operation.LoanId!.Value);
                    if (balanceBeforeRepayment < operation.Amount)
                    {
                        throw new InvalidOperationException($"Loan repayment exceeds current loan balance for loan {operation.LoanId.Value}.");
                    }

                    state.LoanBalances[operation.LoanId.Value] = balanceBeforeRepayment - operation.Amount;
                    state.MainBalance += operation.Amount;
                    state.TotalLoanRepaid += operation.Amount;
                    break;
                case InvestmentOperationType.LoanInterestAccrual:
                    EnsureLoanId(operation);
                    state.LoanBalances[operation.LoanId!.Value] = GetLoanBalance(state.LoanBalances, operation.LoanId.Value) + operation.Amount;
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported operation type '{operation.Type}'.");
            }

            state.Operations.Add(new LedgerOperationProjection
            {
                Operation = operation,
                MainBalanceAfter = state.MainBalance,
                LoanBalanceAfter = operation.LoanId.HasValue ? GetLoanBalance(state.LoanBalances, operation.LoanId.Value) : null
            });
        }

        state.TotalInLoans = state.LoanBalances.Values.Where(value => value > 0).Sum();
        return state;
    }

    private static decimal GetLoanBalance(Dictionary<int, decimal> loanBalances, int loanId)
    {
        return loanBalances.TryGetValue(loanId, out var value) ? value : 0m;
    }

    private static void EnsureLoanId(InvestmentOperation operation)
    {
        if (!operation.LoanId.HasValue)
        {
            throw new InvalidOperationException($"LoanId is required for operation type '{operation.Type}'.");
        }
    }

    private static void EnsureMainBalanceNonNegative(decimal mainBalance, InvestmentOperation operation)
    {
        if (mainBalance < 0)
        {
            throw new InvalidOperationException($"Main investment balance cannot be negative. Operation {operation.Type} on {operation.Date:yyyy-MM-dd} would break this rule.");
        }
    }
}
