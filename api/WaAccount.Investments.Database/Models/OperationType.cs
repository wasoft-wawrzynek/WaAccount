namespace WaAccount.Investments.Database.Models;

public enum OperationType
{
    ExternalFlow = 0,
    Transfer = 1,
    IncomeCredit = 2,
    MarketValuationAdjustment = 3,
    LoanInterestAccrual = 4,
}