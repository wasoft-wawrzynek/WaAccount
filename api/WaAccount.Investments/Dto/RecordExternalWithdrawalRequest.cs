namespace WaAccount.Investments.Dto;

public record RecordExternalWithdrawalRequest(
    int AccountId,
    DateTime Date,
    decimal AmountPln,
    string? Note
);
