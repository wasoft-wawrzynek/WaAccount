namespace WaAccount.Mortgage.Dto;

public record OverpaymentStats(OverpaymentPeriodStats LastSixMonths, OverpaymentPeriodStats LastYear, OverpaymentPeriodStats AllTime);

public record OverpaymentPeriodStats(decimal AvgOverpayment, decimal AvgTotal);
