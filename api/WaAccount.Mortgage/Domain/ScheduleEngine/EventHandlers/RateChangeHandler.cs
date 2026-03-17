using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class RateChangeHandler : ILoanEventHandler<InterestRateChangeEvent>
{
    public void Handle(InterestRateChangeEvent loanEvent, ScheduleSimulationState state)
    {
        state.CurrentWiborRate = loanEvent.NewWiborRate;
        state.RecalculateInstallmentAmount();
    }
}
