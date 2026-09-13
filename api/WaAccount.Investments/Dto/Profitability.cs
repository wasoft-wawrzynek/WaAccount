namespace WaAccount.Investments.Dto;

public record Profitability(
    IReadOnlyList<AccountProfitability> Accounts
);
