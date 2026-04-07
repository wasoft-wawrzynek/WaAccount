using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Domain.Exceptions;
using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class OverpaymentHandler : ILoanEventHandler<OverpaymentEvent>
{
    public void Handle(OverpaymentEvent loanEvent, ScheduleSimulationState state)
    {
        state.Interest.Accrue(state.CurrentPrincipal, state.CurrentAnnualRate, loanEvent.Date);
        var accruedInterest = state.Interest.Settle();

        var principalReduction = Math.Round(loanEvent.Amount - accruedInterest, 2, MidpointRounding.AwayFromZero);
        if (principalReduction <= 0)
        {
            throw new InvalidOperationException("Overpayment amount must exceed accrued interest to reduce principal.");
        }

        var overpaymentBreakdown = new OverpaymentBreakdown(loanEvent.Date, accruedInterest, principalReduction);

        if (principalReduction >= state.CurrentPrincipal)
        {
            throw new OverpaymentExceedsBalanceException(state.CurrentPrincipal, overpaymentBreakdown);
        }

        var newPrincipal = Math.Round(state.CurrentPrincipal - principalReduction, 2, MidpointRounding.AwayFromZero);

        state.CurrentPrincipal = newPrincipal;

        state.OverpaymentBreakdowns.Add(overpaymentBreakdown);

        state.CurrentInstallmentAmount = !state.IsInGracePeriod && state.CurrentPrincipal > 0m
            ? ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.CurrentAnnualRate, state.RemainingInstallments)
            : 0m;
    }
}
