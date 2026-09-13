namespace WaAccount.Investments.Dto;

public record RecordSelfLoanRepaymentRequest(
    DateTime Date,
    decimal Amount,
    string? Note
);
