using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class DisbursementHandler : ILoanEventHandler<DisbursementEvent>
{
    public void Handle(DisbursementEvent loanEvent, ScheduleSimulationState state)
    {
        state.AccruedInterest += ScheduleHelper.CalculateInterest(state.CurrentPrincipal, state.AnnualRate, state.LastInterestCalculationDate, loanEvent.Date);
        state.LastInterestCalculationDate = loanEvent.Date;

        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal + loanEvent.Amount, 2, MidpointRounding.AwayFromZero);

        if (state.IsInGracePeriod)
        {
            state.CurrentInstallmentAmount = 0m;
            return;
        }

        state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments);
    }
}
