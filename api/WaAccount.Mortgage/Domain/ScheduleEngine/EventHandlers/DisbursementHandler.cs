using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class DisbursementHandler : ILoanEventHandler<DisbursementEvent>
{
    public void Handle(DisbursementEvent loanEvent, ScheduleSimulationState state)
    {
        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal + loanEvent.Amount, 2, MidpointRounding.AwayFromZero);
        state.PeriodTrancheAmount = Math.Round(state.PeriodTrancheAmount + loanEvent.Amount, 2, MidpointRounding.AwayFromZero);
        state.RecalculateInstallmentAmount();
    }
}
