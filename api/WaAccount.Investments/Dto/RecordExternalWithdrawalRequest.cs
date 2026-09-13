namespace WaAccount.Investments.Dto;

public record RecordExternalWithdrawalRequest(
    DateTime Date,
    decimal AmountPln,
    string? Note
);
