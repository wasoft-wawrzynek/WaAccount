namespace WaAccount.Investments.Dto;

public record RecordInternalTransferRequest(
    DateTime Date,
    int SourceAccountId,
    int TargetAccountId,
    decimal AmountPln,
    decimal? TargetAmountForeign,
    string? Note
);
