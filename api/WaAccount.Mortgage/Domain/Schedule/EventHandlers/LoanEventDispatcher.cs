using WaAccount.Mortgage.Domain.Schedule;
using WaAccount.Mortgage.Domain.Schedule.Events;

namespace WaAccount.Mortgage.Domain.Schedule.EventHandlers;

public class LoanEventDispatcher
{
    private readonly DisbursementHandler disbursementHandler = new();
    private readonly InstallmentDueHandler installmentHandler = new();
    private readonly OverpaymentHandler overpaymentHandler = new();
    private readonly RateChangeHandler rateChangeHandler = new();

    public void Dispatch(LoanEvent loanEvent, ScheduleSimulationState state)
    {
        switch (loanEvent)
        {
            case DisbursementEvent disbursementEvent:
                disbursementHandler.Handle(disbursementEvent, state);
                break;
            case InstallmentDueEvent installmentDueEvent:
                installmentHandler.Handle(installmentDueEvent, state);
                break;
            case OverpaymentEvent overpaymentEvent:
                overpaymentHandler.Handle(overpaymentEvent, state);
                break;
            case RateChangeEvent rateChangeEvent:
                rateChangeHandler.Handle(rateChangeEvent, state);
                break;
            default:
                throw new InvalidOperationException($"Unsupported loan event type: {loanEvent.GetType().Name}");
        }
    }
}
