namespace WaAccount.Investments.Dto;

public record SelfLoan(
    int Id,
    string Name,
    decimal InterestRatePercent,
    decimal CurrentBalance,
    bool IsActive
);
