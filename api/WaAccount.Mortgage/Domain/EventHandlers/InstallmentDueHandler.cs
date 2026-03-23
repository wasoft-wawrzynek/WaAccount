using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Domain.Models;

namespace WaAccount.Mortgage.Domain.EventHandlers;

public class InstallmentDueHandler : ILoanEventHandler<InstallmentDueEvent>
{
    public void Handle(InstallmentDueEvent loanEvent, ScheduleSimulationState state)
    {
        if (loanEvent.InstallmentNumber != state.NextInstallmentNumber)
        {
            return;
        }

        var payment = CalculatePaymentAmounts(loanEvent, state);

        var entry = new ScheduleEntry(
            InstallmentNumber: loanEvent.InstallmentNumber,
            PaymentDate: loanEvent.Date,
            BalanceBefore: state.PeriodStartPrincipal,
            Payment: payment,
            AnnualInterestRate: state.CurrentAnnualRate,
            IsGracePeriod: state.IsInGracePeriod);
        state.Entries.Add(entry);

        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal - payment.PrincipalAmount, 2, MidpointRounding.AwayFromZero);

        state.NextInstallmentNumber++;
        state.PeriodStartPrincipal = state.CurrentPrincipal;

        if (!state.HasInstallmentsRemaining || state.CurrentPrincipal <= 0)
        {
            state.CurrentInstallmentAmount = 0m;
        }
    }

    private static Payment CalculatePaymentAmounts(InstallmentDueEvent loanEvent, ScheduleSimulationState state)
    {
        state.Interest.Accrue(state.CurrentPrincipal, state.CurrentAnnualRate, loanEvent.Date);
        var interestAmount = state.Interest.Settle();

        if (state.IsInGracePeriod)
        {
            return new Payment(interestAmount, interestAmount, 0m);
        }

        if (loanEvent.InstallmentNumber == state.EffectiveTotalInstallments)
        {
            return new Payment(interestAmount + state.CurrentPrincipal, interestAmount, state.CurrentPrincipal);
        }

        var principalAmount = state.CurrentInstallmentAmount - interestAmount;
        if (principalAmount > state.CurrentPrincipal)
        {
            return new Payment(interestAmount + state.CurrentPrincipal, interestAmount, state.CurrentPrincipal);
        }

        return new Payment(state.CurrentInstallmentAmount, interestAmount, principalAmount);
    }
}
