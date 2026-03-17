using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

public class ScheduleSimulationState
{
    public ScheduleContext Context { get; set; } = new();
    public List<ScheduleEntry> Entries { get; } = [];

    public int EffectiveTotalInstallments { get; set; }
    public int NextInstallmentNumber { get; set; } = 1;

    public decimal CurrentPrincipal { get; set; }
    public decimal CurrentWiborRate { get; set; }
    public decimal CurrentInstallmentAmount { get; set; }

    public DateTime LastEventDate { get; set; }
    public DateTime PeriodStartDate { get; set; }
    public decimal PeriodStartPrincipal { get; set; }
    public decimal PeriodTrancheAmount { get; set; }
    public decimal AccruedInterest { get; set; }

    public decimal AnnualRate => Context.BankMargin + CurrentWiborRate;
    public bool HasInstallmentsRemaining => NextInstallmentNumber <= EffectiveTotalInstallments;
    public int RemainingInstallments => Math.Max(0, EffectiveTotalInstallments - NextInstallmentNumber + 1);

    public void RecalculateInstallmentAmount()
    {
        if (!HasInstallmentsRemaining || CurrentPrincipal <= 0)
        {
            CurrentInstallmentAmount = 0m;
            return;
        }

        var amortizingInstallments = NextInstallmentNumber <= Context.GracePeriodMonths
            ? EffectiveTotalInstallments - Context.GracePeriodMonths
            : RemainingInstallments;

        if (amortizingInstallments <= 0)
        {
            CurrentInstallmentAmount = 0m;
            return;
        }

        CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(CurrentPrincipal, AnnualRate, amortizingInstallments);
    }
}
