using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain;

public class ScheduleSimulationState
{
    public List<ScheduleEntry> Entries { get; } = [];
    public List<OverpaymentBreakdown> OverpaymentBreakdowns { get; } = [];

    public bool IsInGracePeriod { get; set; }
    public int EffectiveTotalInstallments { get; set; }
    public int NextInstallmentNumber { get; set; } = 1;

    public decimal CurrentPrincipal { get; set; }
    public decimal CurrentAnnualRate { get; set; }
    public decimal CurrentInstallmentAmount { get; set; }

    public required InterestCalculationState Interest { get; set; }

    public decimal PeriodStartPrincipal { get; set; }

    public bool HasInstallmentsRemaining => NextInstallmentNumber <= EffectiveTotalInstallments;
    public int RemainingInstallments => Math.Max(0, EffectiveTotalInstallments - NextInstallmentNumber + 1);
}

public class InterestCalculationState(DateTime startDate)
{
    public decimal AccruedInterest { get; private set; } = 0m;
    public DateTime LastCalculationDate { get; private set; } = startDate;

    public void Accrue(decimal principal, decimal annualRate, DateTime calculationDate)
    {
        if (calculationDate < LastCalculationDate)
        {
            throw new InvalidOperationException("Calculation date cannot be earlier than the last calculation date.");
        }

        AccruedInterest += ScheduleHelper.CalculateInterest(principal, annualRate, LastCalculationDate, calculationDate);
        LastCalculationDate = calculationDate;
    }

    public decimal Settle()
    {
        var interestToPay = AccruedInterest;
        AccruedInterest = 0m;
        return interestToPay;
    }
}
