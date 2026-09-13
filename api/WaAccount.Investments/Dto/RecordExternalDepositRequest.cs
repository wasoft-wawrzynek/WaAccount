namespace WaAccount.Investments.Dto;

public record RecordExternalDepositRequest(
    int AccountId,
    DateTime Date,
    decimal AmountPln,
    string? Note
);
