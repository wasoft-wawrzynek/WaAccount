using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class InstallmentDueHandler : ILoanEventHandler<InstallmentDueEvent>
{
    public void Handle(InstallmentDueEvent loanEvent, ScheduleSimulationState state)
    {
        if (loanEvent.InstallmentNumber != state.NextInstallmentNumber)
        {
            return;
        }

        var interestAmount = Math.Round(state.AccruedInterest, 2, MidpointRounding.AwayFromZero);
        var (PrincipalAmount, InstallmentAmount) = CalculatePaymentAmounts(loanEvent, state, interestAmount);

        var daysInPeriod = (int)(loanEvent.Date - state.PeriodStartDate).TotalDays;

        state.Entries.Add(new ScheduleEntry
        {
            InstallmentNumber = loanEvent.InstallmentNumber,
            PaymentDate = loanEvent.Date,
            OutstandingPrincipal = state.PeriodStartPrincipal,
            TrancheAmount = state.PeriodTrancheAmount,
            InstallmentAmount = InstallmentAmount,
            InterestAmount = interestAmount,
            PrincipalAmount = PrincipalAmount,
            DaysInPeriod = daysInPeriod,
            AnnualInterestRate = state.CurrentAnnualRate,
            IsGracePeriod = loanEvent.IsGracePeriod
        });

        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal - PrincipalAmount, 2, MidpointRounding.AwayFromZero);
        state.AccruedInterest = 0m;
        state.LastEventDate = loanEvent.Date;

        state.NextInstallmentNumber++;
        state.PeriodStartDate = loanEvent.Date;
        state.PeriodStartPrincipal = state.CurrentPrincipal;
        state.PeriodTrancheAmount = 0m;

        if (loanEvent.EndsGracePeriod)
        {
            state.IsInGracePeriod = false;
            state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments);
        }

        if (!state.HasInstallmentsRemaining || state.CurrentPrincipal <= 0)
        {
            state.CurrentInstallmentAmount = 0m;
        }
    }

    private static (decimal PrincipalAmount, decimal InstallmentAmount) CalculatePaymentAmounts(InstallmentDueEvent loanEvent, ScheduleSimulationState state, decimal interestAmount)
    {
        if (loanEvent.IsGracePeriod)
        {
            return (0m, interestAmount);
        }

        if (state.CurrentInstallmentAmount == 0m)
        {
            state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments);
        }

        if (loanEvent.InstallmentNumber == state.EffectiveTotalInstallments)
        {
            return (state.CurrentPrincipal, interestAmount + state.CurrentPrincipal);
        }

        var principalAmount = state.CurrentInstallmentAmount - interestAmount;
        if (principalAmount > state.CurrentPrincipal)
        {
            return (state.CurrentPrincipal, interestAmount + state.CurrentPrincipal);
        }

        return (principalAmount, state.CurrentInstallmentAmount);
    }
}
