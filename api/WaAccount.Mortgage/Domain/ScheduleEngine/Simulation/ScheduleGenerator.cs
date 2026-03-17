using WaAccount.Mortgage.Domain.ScheduleEngine.Domain;
using WaAccount.Mortgage.Domain.ScheduleEngine.EventHandlers;
using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

public class ScheduleGenerator
{
    private readonly LoanEventDispatcher dispatcher = new();

    public IReadOnlyList<ScheduleEntry> Generate(ScheduleContext context)
    {
        var timelineResult = BuildEventTimeline(context);
        RunSimulation(timelineResult.Timeline, timelineResult.InitialState);
        return timelineResult.InitialState.Entries;
    }

    public (ScheduleSimulationState InitialState, IReadOnlyList<LoanEvent> Timeline) BuildEventTimeline(ScheduleContext context)
    {
        if (context.Disbursements.Count == 0)
        {
            throw new InvalidOperationException("At least one disbursement is required to generate the schedule.");
        }

        var disbursements = context.Disbursements
            .Select(disbursement => new ScheduleDisbursement
            {
                Date = ScheduleContext.NormalizeUtcDate(disbursement.Date),
                Amount = disbursement.Amount
            })
            .OrderBy(disbursement => disbursement.Date)
            .ToList();

        var overpayments = context.Overpayments
            .Select(overpayment => new ScheduleOverpayment
            {
                Date = ScheduleContext.NormalizeUtcDate(overpayment.Date),
                Amount = overpayment.Amount
            })
            .OrderBy(overpayment => overpayment.Date)
            .ToList();

        var rateChanges = context.InterestRateChanges
            .Select(change => new ScheduleInterestRateChange
            {
                EffectiveDate = ScheduleContext.NormalizeUtcDate(change.EffectiveDate),
                NewWiborRate = change.NewWiborRate
            })
            .OrderBy(change => change.EffectiveDate)
            .ToList();

        var normalizedContext = new ScheduleContext
        {
            LoanStartDate = ScheduleContext.NormalizeUtcDate(context.LoanStartDate),
            TotalInstallments = context.TotalInstallments,
            GracePeriodMonths = context.GracePeriodMonths,
            InstallmentDay = context.InstallmentDay,
            WiborFrequencyMonths = context.WiborFrequencyMonths,
            BankMargin = context.BankMargin,
            Disbursements = disbursements,
            Overpayments = overpayments,
            InterestRateChanges = rateChanges
        };

        var firstDisbursement = disbursements.OrderBy(d => d.Date).First();
        var firstDisbursementDate = firstDisbursement.Date;
        var initialWibor = normalizedContext.GetWiborRateForDate(firstDisbursementDate);

        var effectiveTotalInstallments = ScheduleHelper.GetEffectiveInstallmentCount(
            normalizedContext.TotalInstallments,
            firstDisbursementDate,
            normalizedContext.InstallmentDay);

        var state = new ScheduleSimulationState
        {
            Context = normalizedContext,
            EffectiveTotalInstallments = effectiveTotalInstallments,
            CurrentWiborRate = initialWibor,
            LastEventDate = firstDisbursementDate,
            PeriodStartDate = firstDisbursementDate,
            PeriodStartPrincipal = firstDisbursement.Amount
        };

        var timeline = BuildEvents(normalizedContext, firstDisbursementDate, effectiveTotalInstallments);
        return (state, timeline);
    }

    public void RunSimulation(IReadOnlyList<LoanEvent> timeline, ScheduleSimulationState state)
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
            var segmentInterest = ScheduleHelper.CalculateInterest(
                state.CurrentPrincipal,
                state.AnnualRate,
                state.LastEventDate,
                targetDate);

            state.AccruedInterest = Math.Round(state.AccruedInterest + segmentInterest, 2, MidpointRounding.AwayFromZero);
        }

        state.LastEventDate = targetDate;
    }

    private static IReadOnlyList<LoanEvent> BuildEvents(ScheduleContext context, DateTime firstDisbursementDate, int effectiveTotalInstallments)
    {
        var events = new List<LoanEvent>();

        events.AddRange(context.Disbursements.Select(disbursement =>
            new DisbursementEvent(disbursement.Date, disbursement.Amount)));

        events.AddRange(context.Overpayments.Select(overpayment =>
            new OverpaymentEvent(overpayment.Date, overpayment.Amount)));

        events.AddRange(context.InterestRateChanges
            .Where(change => change.EffectiveDate > firstDisbursementDate)
            .Select(change => new InterestRateChangeEvent(change.EffectiveDate, change.NewWiborRate)));

        var previousPaymentDate = firstDisbursementDate;
        for (var installmentNumber = 1; installmentNumber <= effectiveTotalInstallments; installmentNumber++)
        {
            var paymentDate = ScheduleHelper.GetNextPaymentDate(previousPaymentDate, context.InstallmentDay);
            events.Add(new InstallmentDueEvent(paymentDate, installmentNumber));
            previousPaymentDate = paymentDate;
        }

        return events
            .OrderBy(loanEvent => loanEvent.Date)
            .ThenBy(loanEvent => loanEvent.Priority)
            .ToList();
    }
}
