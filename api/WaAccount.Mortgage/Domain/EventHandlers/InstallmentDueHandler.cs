using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Domain.Models;
using WaAccount.Mortgage.Helpers;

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
            IsGracePeriod: loanEvent.IsGracePeriod);
        state.Entries.Add(entry);

        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal - payment.PrincipalAmount, 2, MidpointRounding.AwayFromZero);
        state.AccruedInterest = 0m;
        state.LastInterestCalculationDate = loanEvent.Date;

        state.NextInstallmentNumber++;
        state.PeriodStartPrincipal = state.CurrentPrincipal;

        if (loanEvent.EndsGracePeriod)
        {
            state.IsInGracePeriod = false;
            state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments);
        }

        if (!state.HasInstallmentsRemaining || state.CurrentPrincipal <= 0)
        {
            state.CurrentInstallmentAmount = 0m;
        }
    }

    private static Payment CalculatePaymentAmounts(InstallmentDueEvent loanEvent, ScheduleSimulationState state)
    {
        var interestAmount = state.AccruedInterest + ScheduleHelper.CalculateInterest(state.CurrentPrincipal, state.AnnualRate, state.LastInterestCalculationDate, loanEvent.Date);

        if (loanEvent.IsGracePeriod)
        {
            return new Payment(interestAmount, interestAmount, 0m);
        }

        // TODO: WTF? Improve this logic. Why do we need to calculate the installment amount here? Shouldn't it be calculated at the beginning of the period and stored in the state?
        if (state.CurrentInstallmentAmount == 0m)
        {
            state.CurrentInstallmentAmount = ScheduleHelper.CalculateAnnuityInstallment(state.CurrentPrincipal, state.AnnualRate, state.RemainingInstallments);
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
