using WaAccount.Mortgage.Domain.Events;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public interface ILoanEventHandler<in TEvent> where TEvent : LoanEvent
{
    /// <summary>
    /// Applies the loan event to the schedule simulation state.
    /// </summary>
    void Handle(TEvent loanEvent, ScheduleSimulationState state);
}
