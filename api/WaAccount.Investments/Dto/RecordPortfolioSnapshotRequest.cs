namespace WaAccount.Investments.Dto;

public record RecordPortfolioSnapshotRequest(
    DateTime Date,
    decimal? ValueForeign,
    string? Note
);
