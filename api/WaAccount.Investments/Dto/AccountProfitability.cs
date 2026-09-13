namespace WaAccount.Investments.Dto;

public record AccountProfitability(
    int AccountId,
    string AccountName,
    string Currency,
    IReadOnlyList<YearProfitability> YearlyResults
);
