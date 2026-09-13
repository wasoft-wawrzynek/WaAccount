namespace WaAccount.Investments.Dto;

public record CreateSelfLoanRequest(
    string Name,
    decimal? InterestRatePercent
);
