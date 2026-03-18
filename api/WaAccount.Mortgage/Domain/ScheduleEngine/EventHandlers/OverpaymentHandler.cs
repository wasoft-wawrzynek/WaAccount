using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class OverpaymentHandler : ILoanEventHandler<OverpaymentEvent>
{
    public void Handle(OverpaymentEvent loanEvent, ScheduleSimulationState state)
    {
        var principalReduction = Math.Round(loanEvent.Amount - state.AccruedInterest, 2, MidpointRounding.AwayFromZero);
        if (principalReduction <= 0)
        {
            throw new InvalidOperationException("Overpayment amount must exceed accrued interest.");
        }

        var newPrincipal = Math.Round(state.CurrentPrincipal - principalReduction, 2, MidpointRounding.AwayFromZero);
        if (newPrincipal <= 0)
        {
            throw new InvalidOperationException("Overpayment exceeds remaining principal.");
        }

        state.CurrentPrincipal = newPrincipal;
        state.AccruedInterest = 0m;
        state.LastEventDate = loanEvent.Date;
        state.PeriodStartDate = loanEvent.Date;
        state.PeriodStartPrincipal = state.CurrentPrincipal;
        state.PeriodTrancheAmount = 0m;

        state.CurrentInstallmentAmount = !state.IsInGracePeriod
            ? ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments)
            : 0m;
    }
}
