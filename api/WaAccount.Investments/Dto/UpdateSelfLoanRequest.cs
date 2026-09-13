namespace WaAccount.Investments.Dto;

public record UpdateSelfLoanRequest(
    string Name,
    decimal InterestRatePercent,
    bool IsActive
);
