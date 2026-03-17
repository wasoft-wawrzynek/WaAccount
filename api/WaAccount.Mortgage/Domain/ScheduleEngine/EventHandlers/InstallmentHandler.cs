using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;

public class InstallmentHandler : ILoanEventHandler<InstallmentDueEvent>
{
    public void Handle(InstallmentDueEvent loanEvent, ScheduleSimulationState state)
    {
        if (loanEvent.InstallmentNumber != state.NextInstallmentNumber)
        {
            return;
        }

        var isGracePeriod = loanEvent.InstallmentNumber <= state.Context.GracePeriodMonths;
        var interestAmount = Math.Round(state.AccruedInterest, 2, MidpointRounding.AwayFromZero);
        decimal principalAmount;
        decimal installmentAmount;

        if (isGracePeriod)
        {
            principalAmount = 0m;
            installmentAmount = interestAmount;
        }
        else
        {
            if (state.CurrentInstallmentAmount == 0m)
            {
                state.RecalculateInstallmentAmount();
            }

            if (loanEvent.InstallmentNumber == state.EffectiveTotalInstallments)
            {
                principalAmount = state.CurrentPrincipal;
                installmentAmount = interestAmount + principalAmount;
            }
            else
            {
                principalAmount = state.CurrentInstallmentAmount - interestAmount;
                if (principalAmount > state.CurrentPrincipal)
                {
                    principalAmount = state.CurrentPrincipal;
                    installmentAmount = interestAmount + principalAmount;
                }
                else
                {
                    installmentAmount = state.CurrentInstallmentAmount;
                }
            }
        }

        var daysInPeriod = (int)(loanEvent.Date - state.PeriodStartDate).TotalDays;

        state.Entries.Add(new ScheduleEntry
        {
            InstallmentNumber = loanEvent.InstallmentNumber,
            PaymentDate = loanEvent.Date,
            OutstandingPrincipal = state.PeriodStartPrincipal,
            TrancheAmount = state.PeriodTrancheAmount,
            InstallmentAmount = installmentAmount,
            InterestAmount = interestAmount,
            PrincipalAmount = principalAmount,
            DaysInPeriod = daysInPeriod,
            WiborRate = state.CurrentWiborRate,
            BankMargin = state.Context.BankMargin,
            IsGracePeriod = isGracePeriod
        });

        state.CurrentPrincipal = Math.Round(state.CurrentPrincipal - principalAmount, 2, MidpointRounding.AwayFromZero);
        state.AccruedInterest = 0m;
        state.LastEventDate = loanEvent.Date;

        state.NextInstallmentNumber++;
        state.PeriodStartDate = loanEvent.Date;
        state.PeriodStartPrincipal = state.CurrentPrincipal;
        state.PeriodTrancheAmount = 0m;

        if (state.NextInstallmentNumber == state.Context.GracePeriodMonths + 1)
        {
            state.RecalculateInstallmentAmount();
        }

        if (!state.HasInstallmentsRemaining || state.CurrentPrincipal <= 0)
        {
            state.CurrentInstallmentAmount = 0m;
        }
    }
}
