namespace WaAccount.Investments.Dto;

public record RecordSelfLoanWithdrawalRequest(
    DateTime Date,
    decimal Amount,
    string? Note
);
