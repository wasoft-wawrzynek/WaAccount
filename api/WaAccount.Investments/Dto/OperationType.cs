namespace WaAccount.Investments.Dto;

public enum OperationType
{
    Deposit = 0,
    Withdrawal = 1,
    LoanDisbursement = 2,
    LoanRepayment = 3,
    LoanInterestAccrual = 4,
    IncomeCredit = 5,
    MarketValuationAdjustment = 6,
    Transfer = 7
}