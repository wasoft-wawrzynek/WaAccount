using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;
using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

public class ScheduleGenerator
{
    private readonly LoanEventDispatcher dispatcher = new();

    public List<ScheduleEntry> Generate(ScheduleContext context)
    {
        var timelineResult = BuildEventTimeline(context);
        RunSimulation(timelineResult.Timeline, timelineResult.InitialState);
        return timelineResult.InitialState
            .Entries
            .OrderBy(e => e.InstallmentNumber)
            .ToList();
    }

    private (ScheduleSimulationState InitialState, IEnumerable<LoanEvent> Timeline) BuildEventTimeline(ScheduleContext context)
    {
        if (context.Disbursements.Count == 0)
        {
            throw new InvalidOperationException("At least one disbursement is required to generate the schedule.");
        }

        var firstDisbursement = context.Disbursements.OrderBy(d => d.Date).First();
        var firstDisbursementDate = firstDisbursement.Date;
        var initialAnnualRate = context.GetAnnualRateForDate(firstDisbursementDate);

        var effectiveTotalInstallments = ScheduleHelper.GetEffectiveInstallmentCount(context.TotalInstallments, firstDisbursementDate, context.InstallmentDay);

        var state = new ScheduleSimulationState
        {
            IsInGracePeriod = context.GracePeriodMonths > 0,
            EffectiveTotalInstallments = effectiveTotalInstallments,
            CurrentAnnualRate = initialAnnualRate,
            LastEventDate = firstDisbursementDate,
            PeriodStartDate = firstDisbursementDate,
            PeriodStartPrincipal = firstDisbursement.Amount
        };

        var timeline = BuildEvents(context, firstDisbursementDate, effectiveTotalInstallments);
        return (state, timeline);
    }

    private void RunSimulation(IEnumerable<LoanEvent> timeline, ScheduleSimulationState state)
    {
        foreach (var loanEvent in timeline)
        {
            AccrueInterestUntil(loanEvent.Date, state);
            dispatcher.Dispatch(loanEvent, state);

            if (state.CurrentPrincipal <= 0 && !state.HasInstallmentsRemaining)
            {
                break;
            }
        }
    }

    private static void AccrueInterestUntil(DateTime targetDate, ScheduleSimulationState state)
    {
        if (targetDate < state.LastEventDate)
        {
            throw new InvalidOperationException("Event timeline must be chronological.");
        }

        if (targetDate == state.LastEventDate)
        {
            return;
        }

        if (state.CurrentPrincipal > 0)
        {
            var segmentInterest = ScheduleHelper.CalculateInterest(state.CurrentPrincipal, state.AnnualRate, state.LastEventDate, targetDate);

            state.AccruedInterest = Math.Round(state.AccruedInterest + segmentInterest, 2, MidpointRounding.AwayFromZero);
        }

        state.LastEventDate = targetDate;
    }

    private static IEnumerable<LoanEvent> BuildEvents(ScheduleContext context, DateTime firstDisbursementDate, int effectiveTotalInstallments)
    {
        var events = new List<LoanEvent>();

        events.AddRange(context.Disbursements.Select(disbursement => new DisbursementEvent(disbursement.Date, disbursement.Amount)));

        events.AddRange(context.Overpayments.Select(overpayment => new OverpaymentEvent(overpayment.Date, overpayment.Amount)));

        events.AddRange(context.InterestRateChanges
            .Where(change => change.EffectiveDate > firstDisbursementDate)
            .Select(change => new RateChangeEvent(change.EffectiveDate, change.AnnualInterestRate)));

        var previousPaymentDate = firstDisbursementDate;
        for (var installmentNumber = 1; installmentNumber <= effectiveTotalInstallments; installmentNumber++)
        {
            var paymentDate = ScheduleHelper.GetNextPaymentDate(previousPaymentDate, context.InstallmentDay);
            var isGracePeriod = installmentNumber <= context.GracePeriodMonths;
            var endsGracePeriod = context.GracePeriodMonths > 0 && installmentNumber == context.GracePeriodMonths;

            events.Add(new InstallmentDueEvent(paymentDate, installmentNumber, isGracePeriod, endsGracePeriod));
            previousPaymentDate = paymentDate;
        }

        return events
            .OrderBy(loanEvent => loanEvent.Date)
            .ThenBy(loanEvent => loanEvent.Priority);
    }
}
