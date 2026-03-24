using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Dto;

public record MortgageStats(CostStats Costs, ProgressStats Progress);

public record CostStats(decimal CurrentBalance, PaymentStats CurrentOverpayments, PaymentStats CurrentInstallments, PaymentStats PredictedInstallments)
{
    public PaymentStats PredictedTotal => 
        new(CurrentOverpayments.Principal + PredictedInstallments.Principal, 
            CurrentOverpayments.Interest + PredictedInstallments.Interest, 
            CurrentOverpayments.Total + PredictedInstallments.Total);
}

public record ProgressStats(int InstallmentsPaid, int InstallmentsTotal, decimal PrincipalPaid, decimal PrincipalTotal)
{
    public decimal InstallmentsProgress => MathHelper.Percentage(InstallmentsPaid, InstallmentsTotal);
    public decimal PrincipalProgress => MathHelper.Percentage(PrincipalPaid, PrincipalTotal);
}

public record PaymentStats(decimal Principal, decimal Interest, decimal Total);
