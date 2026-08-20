using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Dto;

public record MortgageStats(
    decimal CurrentBalance,
    MortgageProgressStats Progress,
    NextInstallmentStats NextInstallment,
    PaymentsToDateStats PaymentsToDate,
    MortgageEstimates? Estimates
);

public record MortgageProgressStats(
    ProgressMetric Installments,
    DecimalProgressMetric Principal
);

public record ProgressMetric(int Paid, int Total)
{
    public decimal Percentage => MathHelper.Percentage(Paid, Total);
}

public record DecimalProgressMetric(decimal Paid, decimal Total)
{
    public decimal Percentage => MathHelper.Percentage(Paid, Total);
}

public record NextInstallmentStats(decimal Amount, decimal? SuggestedOverpayment, DateTime? Date, int? DaysLeft, bool OverpaymentRegistered);

public record PaymentsToDateStats(
    PaymentStats Installments,
    PaymentStats Overpayments
);

public record PaymentStats(decimal Principal, decimal Interest, decimal Total);

public record MortgageEstimates(
    DateTime? FinalPayoffDate,
    IReadOnlyCollection<BalanceMilestone> Milestones
);
