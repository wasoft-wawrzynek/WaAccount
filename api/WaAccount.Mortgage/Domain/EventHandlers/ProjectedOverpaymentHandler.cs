using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Domain.Exceptions;
using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class ProjectedOverpaymentHandler : OverpaymentHandler, ILoanEventHandler<ProjectedOverpaymentEvent>
{
    public void Handle(ProjectedOverpaymentEvent loanEvent, ScheduleSimulationState state)
    {
        if (state.CurrentPrincipal <= 0)
        {
            return;
        }

        var overpaymentAmount = loanEvent.TargetMonthlyPayment - state.CurrentInstallmentAmount;
        if (overpaymentAmount <= 0)
        {
            return;
        }

        var overpaymentDate = ScheduleHelper.GetNearestBusinessDay(loanEvent.Date);

        try
        {
            base.Handle(new OverpaymentEvent(overpaymentDate, overpaymentAmount), state);
        }
        catch (OverpaymentExceedsBalanceException exception)
        {
            state.CurrentPrincipal = 0m;
            state.OverpaymentBreakdowns.Add(new OverpaymentBreakdown(overpaymentDate, exception.Overpayment.AccruedInterest, exception.Balance));
            state.CurrentInstallmentAmount = 0m;
        }
    }
}
