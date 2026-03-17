using FluentAssertions;
using WaAccount.Mortgage.Domain.ScheduleEngine.Events;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class ScheduleGeneratorTimelineTests
{
    [Fact]
    public void BuildEventTimeline_InitializesStateAndRespectsEventPriority()
    {
        var context = new ScheduleBuilder()
            .WithLoanStartDate(new DateTime(2023, 1, 10))
            .WithLoanTerms(12, 0, 15)
            .WithBankMargin(0.02m)
            .WithWiborFrequencyMonths(3)
            .WithInitialWiborRate(0.05m)
            .AddDisbursement(new DateTime(2023, 1, 10), 100000m)
            .AddDisbursement(new DateTime(2023, 2, 15), 10000m)
            .AddOverpayment(new DateTime(2023, 2, 15), 1500m)
            .AddInterestRateChange(new DateTime(2023, 2, 15), 0.045m)
            .Build();

        var generator = new ScheduleGenerator();
        var (initialState, timeline) = generator.BuildEventTimeline(context);

        initialState.EffectiveTotalInstallments.Should().Be(11);
        initialState.CurrentPrincipal.Should().Be(0m);
        initialState.CurrentAnnualRate.Should().Be(0.07m); // 0.05 WIBOR + 0.02 margin
        initialState.PeriodStartDate.Should().Be(new DateTime(2023, 1, 10, 0, 0, 0, DateTimeKind.Utc));

        var sameDayEvents = timeline
            .Where(loanEvent => loanEvent.Date == new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc))
            .ToList();

        sameDayEvents.Should().HaveCount(4);
        sameDayEvents[0].Should().BeOfType<DisbursementEvent>();
        sameDayEvents[1].Should().BeOfType<InstallmentDueEvent>();
        sameDayEvents[2].Should().BeOfType<OverpaymentEvent>();
        sameDayEvents[3].Should().BeOfType<RateChangeEvent>();

        timeline.OfType<InstallmentDueEvent>().Should().HaveCount(11);
    }
}
