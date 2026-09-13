namespace WaAccount.Investments.Dto;

public record AccountSummary(
    int Id,
    string Name,
    string Currency,
    string AccountType,
    string LiquidityType,
    decimal CurrentValuePln,
    decimal? CurrentValueForeign
);
