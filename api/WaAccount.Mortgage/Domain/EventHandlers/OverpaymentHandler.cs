using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class OverpaymentHandler : ILoanEventHandler<OverpaymentEvent>
{
    public void Handle(OverpaymentEvent loanEvent, ScheduleSimulationState state)
    {
        var accruedInterest = ScheduleHelper.CalculateInterest(state.CurrentPrincipal, state.AnnualRate, state.LastInterestCalculationDate, loanEvent.Date);
        state.LastInterestCalculationDate = loanEvent.Date;

        var principalReduction = Math.Round(loanEvent.Amount - accruedInterest, 2, MidpointRounding.AwayFromZero);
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
        state.PeriodStartPrincipal = state.CurrentPrincipal;

        state.CurrentInstallmentAmount = !state.IsInGracePeriod
            ? ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments)
            : 0m;
    }
}
