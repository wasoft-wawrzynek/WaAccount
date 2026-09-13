namespace WaAccount.Investments.Dto;

public record YearProfitability(
    int Year,
    decimal StartValuePln,
    decimal EndValuePln,
    decimal NetInvestedPln,
    decimal GainLossPln,
    decimal? ReturnPercent
);
