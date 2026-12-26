using WaAccount.Mortgage.Domain.EventHandlers;
using WaAccount.Mortgage.Domain.Events;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Domain;

public class ScheduleGenerator
{
    private readonly LoanEventDispatcher dispatcher = new();

    public ScheduleGenerationResult Generate(ScheduleContext context)
    {
        var timelineResult = BuildEventTimeline(context);
        RunSimulation(timelineResult.Timeline, timelineResult.InitialState);

        return new ScheduleGenerationResult
        {
            Entries = timelineResult.InitialState
                .Entries
                .OrderBy(entry => entry.InstallmentNumber)
                .ToList(),
            OverpaymentBreakdowns = timelineResult.InitialState
                .OverpaymentBreakdowns
                .OrderBy(breakdown => breakdown.PaymentDate)
                .ToList()
        };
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
            Interest = new InterestCalculationState(firstDisbursementDate)
        };

        var timeline = BuildEvents(context, firstDisbursementDate, effectiveTotalInstallments);
        return (state, timeline);
    }

    private void RunSimulation(IEnumerable<LoanEvent> timeline, ScheduleSimulationState state)
    {
        foreach (var loanEvent in timeline)
        {
            dispatcher.Dispatch(loanEvent, state);

            if (state.CurrentPrincipal <= 0 && !state.HasInstallmentsRemaining)
            {
                break;
            }
        }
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
            var paymentDate = ScheduleHelper.GetNextInstallmentDate(previousPaymentDate, context.InstallmentDay);

            events.Add(new InstallmentDueEvent(paymentDate, installmentNumber));

            if (context.GracePeriodMonths > 0 && installmentNumber == context.GracePeriodMonths)
            {
                events.Add(new GracePeriodEndedEvent(paymentDate));
            }

            if (context.Projection is not null && paymentDate > context.Projection.StartDate)
            {
                events.Add(new ProjectedOverpaymentEvent(paymentDate, context.Projection.MonthlyPayment));
            }

            previousPaymentDate = paymentDate;
        }

        return events
            .OrderBy(loanEvent => loanEvent.Date)
            .ThenBy(loanEvent => loanEvent.Priority);
    }
}
