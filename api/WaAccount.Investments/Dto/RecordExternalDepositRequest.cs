namespace WaAccount.Investments.Dto;

public record RecordExternalDepositRequest(
    DateTime Date,
    decimal AmountPln,
    string? Note
);
