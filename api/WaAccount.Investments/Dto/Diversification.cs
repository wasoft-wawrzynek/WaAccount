namespace WaAccount.Investments.Dto;

public record Diversification(
    decimal TotalValuePln,
    decimal PlnValuePln,
    decimal ForeignValuePln,
    IReadOnlyList<CurrencyBreakdown> ByCurrency,
    IReadOnlyList<LiquidityBreakdown> ByLiquidity,
    IReadOnlyList<TypeBreakdown> ByType
);
