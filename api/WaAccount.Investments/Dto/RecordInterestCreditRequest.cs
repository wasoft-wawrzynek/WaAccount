namespace WaAccount.Investments.Dto;

public record RecordInterestCreditRequest(
    DateTime Date,
    decimal AmountPln,
    decimal? AmountForeign,
    string? Note
);
