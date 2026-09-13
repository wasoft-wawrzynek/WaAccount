namespace WaAccount.Investments.Dto;

public record PortfolioSummary(
    decimal TotalValuePln,
    IReadOnlyList<AccountSummary> Accounts
);
