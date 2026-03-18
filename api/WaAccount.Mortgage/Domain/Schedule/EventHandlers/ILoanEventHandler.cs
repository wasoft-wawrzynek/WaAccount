using WaAccount.Mortgage.Domain.Schedule;
using WaAccount.Mortgage.Domain.Schedule.Events;

namespace WaAccount.Mortgage.Domain.Schedule.EventHandlers;

public interface ILoanEventHandler<in TEvent> where TEvent : LoanEvent
{
    void Handle(TEvent loanEvent, ScheduleSimulationState state);
}
