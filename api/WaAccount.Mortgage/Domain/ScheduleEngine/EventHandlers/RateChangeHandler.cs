using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class RateChangeHandler : ILoanEventHandler<RateChangeEvent>
{
    public void Handle(RateChangeEvent loanEvent, ScheduleSimulationState state)
    {
        state.CurrentAnnualRate = loanEvent.NewAnnualRate;
        state.RecalculateInstallmentAmount();
    }
}
