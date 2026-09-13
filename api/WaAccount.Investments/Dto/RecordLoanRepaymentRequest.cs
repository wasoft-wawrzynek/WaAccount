namespace WaAccount.Investments.Dto;

public record RecordLoanRepaymentRequest(
    int AccountId,
    int LoanId,
    DateTime Date,
    decimal AmountPln,
    string? Note
);
