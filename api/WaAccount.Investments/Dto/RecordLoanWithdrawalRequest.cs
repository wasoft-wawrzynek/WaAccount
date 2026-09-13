namespace WaAccount.Investments.Dto;

public record RecordLoanWithdrawalRequest(
    int AccountId,
    int LoanId,
    DateTime Date,
    decimal AmountPln,
    string? Note
);
