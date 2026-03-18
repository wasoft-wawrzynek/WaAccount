using WaAccount.Mortgage.Domain.Schedule;
using WaAccount.Mortgage.Domain.Schedule.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.Schedule.EventHandlers;

public class DisbursementHandler : ILoanEventHandler<DisbursementEvent>
{
    public void Handle(DisbursementEvent loanEvent, ScheduleSimulationState state)
    {
        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal + loanEvent.Amount, 2, MidpointRounding.AwayFromZero);
        state.PeriodTrancheAmount = Math.Round(state.PeriodTrancheAmount + loanEvent.Amount, 2, MidpointRounding.AwayFromZero);

        if (state.IsInGracePeriod)
        {
            state.CurrentInstallmentAmount = 0m;
            return;
        }

        state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments);
    }
}
