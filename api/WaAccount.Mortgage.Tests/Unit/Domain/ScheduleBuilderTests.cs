using FluentAssertions;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class ScheduleBuilderTests
{
    [Fact]
    public void Build_WithFluentApi_CreatesExpectedContext()
    {
        var context = new ScheduleBuilder()
            .WithLoanStartDate(new DateTime(2023, 3, 22))
            .WithLoanTerms(270, 6, 22)
            .WithBankMargin(0.0181m)
            .WithWiborFrequencyMonths(6)
            .WithInitialWiborRate(0.0695m)
            .AddNextInterestRateChange(0.0566m)
            .AddNextInterestRateChange(0.0586m)
            .AddDisbursement(new DateTime(2023, 4, 20), 583000m)
            .AddDisbursement(new DateTime(2023, 10, 11), 200000m)
            .AddOverpayment(new DateTime(2024, 1, 24), 57000m)
            .Build();

        context.TotalInstallments.Should().Be(270);
        context.GracePeriodMonths.Should().Be(6);
        context.InstallmentDay.Should().Be(22);

        context.InterestRateChanges.Should().HaveCount(3);
        context.InterestRateChanges[0].EffectiveDate.Should().Be(new DateTime(2023, 3, 22));
        context.InterestRateChanges[0].AnnualInterestRate.Should().Be(0.0876m); // 0.0695 + 0.0181
        context.InterestRateChanges[1].EffectiveDate.Should().Be(new DateTime(2023, 9, 22));
        context.InterestRateChanges[1].AnnualInterestRate.Should().Be(0.0747m); // 0.0566 + 0.0181
        context.InterestRateChanges[2].EffectiveDate.Should().Be(new DateTime(2024, 3, 22));
        context.InterestRateChanges[2].AnnualInterestRate.Should().Be(0.0767m); // 0.0586 + 0.0181

        context.Disbursements.Should().HaveCount(2);
        context.Disbursements[0].Date.Should().Be(new DateTime(2023, 4, 20));
        context.Disbursements[1].Date.Should().Be(new DateTime(2023, 10, 11));

        context.Overpayments.Should().ContainSingle();
        context.Overpayments[0].Date.Should().Be(new DateTime(2024, 1, 24));
    }
}
