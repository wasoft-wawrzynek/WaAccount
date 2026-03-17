using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public interface ILoanEventHandler<in TEvent> where TEvent : LoanEvent
{
    void Handle(TEvent loanEvent, ScheduleSimulationState state);
}
