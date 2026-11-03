using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Dto;

public static class EnumMapping
{
    public static InvestmentAccountKind ToDomain(this AccountKind value)
    {
        return value switch
        {
            AccountKind.CapitalProtected => InvestmentAccountKind.CapitalProtected,
            AccountKind.MarketValued => InvestmentAccountKind.MarketValued,
            AccountKind.Loan => InvestmentAccountKind.Loan,
            _ => throw new InvalidOperationException($"Unsupported account kind '{value}'.")
        };
    }

    public static InvestmentAccountLiquidity ToDomain(this AccountLiquidity value)
    {
        return value switch
        {
            AccountLiquidity.Instant => InvestmentAccountLiquidity.Instant,
            AccountLiquidity.Delayed => InvestmentAccountLiquidity.Delayed,
            AccountLiquidity.LockedUntilRetirement => InvestmentAccountLiquidity.LockedUntilRetirement,
            _ => throw new InvalidOperationException($"Unsupported account liquidity '{value}'.")
        };
    }

    public static InvestmentOperationType ToDomain(this OperationType value)
    {
        return value switch
        {
            OperationType.Deposit => InvestmentOperationType.Deposit,
            OperationType.Withdrawal => InvestmentOperationType.Withdrawal,
            OperationType.LoanDisbursement => InvestmentOperationType.LoanDisbursement,
            OperationType.LoanRepayment => InvestmentOperationType.LoanRepayment,
            OperationType.LoanInterestAccrual => InvestmentOperationType.LoanInterestAccrual,
            OperationType.IncomeCredit => InvestmentOperationType.IncomeCredit,
            OperationType.MarketValuationAdjustment => InvestmentOperationType.MarketValuationAdjustment,
            OperationType.Transfer => InvestmentOperationType.Transfer,
            _ => throw new InvalidOperationException($"Unsupported operation type '{value}'.")
        };
    }

    public static AccountKind ToContract(this InvestmentAccountKind value)
    {
        return value switch
        {
            InvestmentAccountKind.CapitalProtected => AccountKind.CapitalProtected,
            InvestmentAccountKind.MarketValued => AccountKind.MarketValued,
            InvestmentAccountKind.Loan => AccountKind.Loan,
            _ => throw new InvalidOperationException($"Unsupported account kind '{value}'.")
        };
    }

    public static AccountLiquidity ToContract(this InvestmentAccountLiquidity value)
    {
        return value switch
        {
            InvestmentAccountLiquidity.Instant => AccountLiquidity.Instant,
            InvestmentAccountLiquidity.Delayed => AccountLiquidity.Delayed,
            InvestmentAccountLiquidity.LockedUntilRetirement => AccountLiquidity.LockedUntilRetirement,
            _ => throw new InvalidOperationException($"Unsupported account liquidity '{value}'.")
        };
    }

    public static OperationType ToContract(this InvestmentOperationType value)
    {
        return value switch
        {
            InvestmentOperationType.Deposit => OperationType.Deposit,
            InvestmentOperationType.Withdrawal => OperationType.Withdrawal,
            InvestmentOperationType.LoanDisbursement => OperationType.LoanDisbursement,
            InvestmentOperationType.LoanRepayment => OperationType.LoanRepayment,
            InvestmentOperationType.LoanInterestAccrual => OperationType.LoanInterestAccrual,
            InvestmentOperationType.IncomeCredit => OperationType.IncomeCredit,
            InvestmentOperationType.MarketValuationAdjustment => OperationType.MarketValuationAdjustment,
            InvestmentOperationType.Transfer => OperationType.Transfer,
            _ => throw new InvalidOperationException($"Unsupported operation type '{value}'.")
        };
    }
}