using DbAccountType = WaAccount.Investments.Database.Models.AccountType;
using DbLiquidity = WaAccount.Investments.Database.Models.Liquidity;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Dto;

public static class EnumMapping
{
    public static DbAccountType ToDomain(this AccountKind value) => value switch
    {
        AccountKind.CapitalProtected => DbAccountType.CapitalProtected,
        AccountKind.MarketValued => DbAccountType.MarketValued,
        AccountKind.Loan => DbAccountType.Loan,
        _ => throw new InvalidOperationException($"Unsupported account kind '{value}'.")
    };

    public static DbLiquidity ToDomain(this AccountLiquidity value) => value switch
    {
        AccountLiquidity.Instant => DbLiquidity.Instant,
        AccountLiquidity.Delayed => DbLiquidity.Delayed,
        AccountLiquidity.LockedUntilRetirement => DbLiquidity.LockedUntilRetirement,
        _ => throw new InvalidOperationException($"Unsupported account liquidity '{value}'.")
    };

    public static DbOperationType ToDomain(this OperationType value) => value switch
    {
        OperationType.ExternalFlow => DbOperationType.ExternalFlow,
        OperationType.Transfer => DbOperationType.Transfer,
        OperationType.IncomeCredit => DbOperationType.IncomeCredit,
        OperationType.MarketValuationAdjustment => DbOperationType.MarketValuationAdjustment,
        OperationType.LoanInterestAccrual => DbOperationType.LoanInterestAccrual,
        _ => throw new InvalidOperationException($"Unsupported operation type '{value}'.")
    };

    public static AccountKind ToContract(this DbAccountType value) => value switch
    {
        DbAccountType.CapitalProtected => AccountKind.CapitalProtected,
        DbAccountType.MarketValued => AccountKind.MarketValued,
        DbAccountType.Loan => AccountKind.Loan,
        _ => throw new InvalidOperationException($"Unsupported account kind '{value}'.")
    };

    public static AccountLiquidity ToContract(this DbLiquidity value) => value switch
    {
        DbLiquidity.Instant => AccountLiquidity.Instant,
        DbLiquidity.Delayed => AccountLiquidity.Delayed,
        DbLiquidity.LockedUntilRetirement => AccountLiquidity.LockedUntilRetirement,
        _ => throw new InvalidOperationException($"Unsupported account liquidity '{value}'.")
    };

    public static OperationType ToContract(this DbOperationType value) => value switch
    {
        DbOperationType.ExternalFlow => OperationType.ExternalFlow,
        DbOperationType.Transfer => OperationType.Transfer,
        DbOperationType.IncomeCredit => OperationType.IncomeCredit,
        DbOperationType.MarketValuationAdjustment => OperationType.MarketValuationAdjustment,
        DbOperationType.LoanInterestAccrual => OperationType.LoanInterestAccrual,
        _ => throw new InvalidOperationException($"Unsupported operation type '{value}'.")
    };
}