using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class LoanEventDispatcher
{
    private readonly DisbursementHandler disbursementHandler = new();
    private readonly InstallmentHandler installmentHandler = new();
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
            case InterestRateChangeEvent rateChangeEvent:
                rateChangeHandler.Handle(rateChangeEvent, state);
                break;
            default:
                throw new InvalidOperationException($"Unsupported loan event type: {loanEvent.GetType().Name}");
        }
    }
}
