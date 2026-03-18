using WaAccount.Mortgage.Domain.Schedule;
using WaAccount.Mortgage.Domain.Schedule.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.Schedule.EventHandlers;

public class RateChangeHandler : ILoanEventHandler<RateChangeEvent>
{
    public void Handle(RateChangeEvent loanEvent, ScheduleSimulationState state)
    {
        state.CurrentAnnualRate = loanEvent.NewAnnualRate;

        state.CurrentInstallmentAmount = !state.IsInGracePeriod
            ? ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments)
            : 0m;
    }
}
