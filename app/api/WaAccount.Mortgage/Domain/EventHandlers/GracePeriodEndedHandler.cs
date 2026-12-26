using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class GracePeriodEndedHandler : ILoanEventHandler<GracePeriodEndedEvent>
{
    public void Handle(GracePeriodEndedEvent _, ScheduleSimulationState state)
    {
        if (!state.IsInGracePeriod)
        {
            return;
        }

        state.IsInGracePeriod = false;
        state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(
            state.CurrentPrincipal,
            state.CurrentAnnualRate,
            state.RemainingInstallments);
    }
}
