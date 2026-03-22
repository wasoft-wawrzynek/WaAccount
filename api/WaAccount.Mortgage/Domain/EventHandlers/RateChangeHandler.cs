using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class RateChangeHandler : ILoanEventHandler<RateChangeEvent>
{
    public void Handle(RateChangeEvent loanEvent, ScheduleSimulationState state)
    {
        state.CurrentAnnualRate = loanEvent.NewAnnualRate;

        state.CurrentInstallmentAmount = !state.IsInGracePeriod
            ? ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.CurrentAnnualRate, state.RemainingInstallments)
            : 0m;
    }
}
