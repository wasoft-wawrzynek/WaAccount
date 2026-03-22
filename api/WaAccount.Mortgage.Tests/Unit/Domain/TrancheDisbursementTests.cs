using FluentAssertions;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class TrancheDisbursementTests
{
    [Fact]
    public void AdditionalTrancheDuringGracePeriod_IncreasesGraceInterestAndCarriesFullBalanceIntoAmortization()
    {
        var annualRate = 0.12m;
        var firstDisbursementDate = new DateTime(2023, 1, 20, 0, 0, 0, DateTimeKind.Utc);
        var secondDisbursementDate = new DateTime(2023, 2, 5, 0, 0, 0, DateTimeKind.Utc);
        var firstPaymentDate = new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc);
        var secondPaymentDate = new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var context = ScheduleContextBuilder.Manually()
            .WithLoanTerms(6, 2, 15)
            .AddInterestRateChange(firstDisbursementDate, annualRate)
            .AddDisbursement(firstDisbursementDate, 100000m)
            .AddDisbursement(secondDisbursementDate, 20000m)
            .Build();

        var schedule = new ScheduleGenerator().Generate(context).Entries;

        var firstInstallment = schedule.Single(entry => entry.InstallmentNumber == 1);
        var secondInstallment = schedule.Single(entry => entry.InstallmentNumber == 2);
        var thirdInstallment = schedule.Single(entry => entry.InstallmentNumber == 3);

        var expectedFirstInterest =
            ScheduleHelper.CalculateInterest(100000m, annualRate, firstDisbursementDate, secondDisbursementDate) +
            ScheduleHelper.CalculateInterest(120000m, annualRate, secondDisbursementDate, firstPaymentDate);
        var expectedSecondInterest = ScheduleHelper.CalculateInterest(120000m, annualRate, firstPaymentDate, secondPaymentDate);
        var expectedFirstAmortizingInstallment = ScheduleHelper.CalculateAnnuityInstallment(120000m, annualRate, 4);

        firstInstallment.IsGracePeriod.Should().BeTrue();
        firstInstallment.BalanceBefore.Should().Be(100000m);
        firstInstallment.Payment.InterestAmount.Should().BeApproximately(expectedFirstInterest, 0.001m);
        firstInstallment.Payment.PrincipalAmount.Should().Be(0m);

        secondInstallment.IsGracePeriod.Should().BeTrue();
        secondInstallment.BalanceBefore.Should().Be(120000m);
        secondInstallment.Payment.InterestAmount.Should().BeApproximately(expectedSecondInterest, 0.001m);
        secondInstallment.Payment.PrincipalAmount.Should().Be(0m);

        thirdInstallment.IsGracePeriod.Should().BeFalse();
        thirdInstallment.BalanceBefore.Should().Be(120000m);
        thirdInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedFirstAmortizingInstallment, 0.001m);
        thirdInstallment.Payment.PrincipalAmount.Should().BeGreaterThan(0m);
    }

    [Fact]
    public void AdditionalTrancheAfterGracePeriod_RecalculatesAmortizingInstallmentsFromDisbursementDate()
    {
        var annualRate = 0.12m;
        var firstDisbursementDate = new DateTime(2023, 1, 20, 0, 0, 0, DateTimeKind.Utc);
        var firstPaymentDate = new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc);
        var secondDisbursementDate = new DateTime(2023, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var secondPaymentDate = new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var context = ScheduleContextBuilder.Manually()
            .WithLoanTerms(6, 1, 15)
            .AddInterestRateChange(firstDisbursementDate, annualRate)
            .AddDisbursement(firstDisbursementDate, 100000m)
            .AddDisbursement(secondDisbursementDate, 20000m)
            .Build();

        var schedule = new ScheduleGenerator().Generate(context).Entries;

        var secondInstallment = schedule.Single(entry => entry.InstallmentNumber == 2);
        var thirdInstallment = schedule.Single(entry => entry.InstallmentNumber == 3);

        var expectedSecondInterest =
            ScheduleHelper.CalculateInterest(100000m, annualRate, firstPaymentDate, secondDisbursementDate) +
            ScheduleHelper.CalculateInterest(120000m, annualRate, secondDisbursementDate, secondPaymentDate);
        var expectedRecalculatedInstallment = ScheduleHelper.CalculateAnnuityInstallment(120000m, annualRate, 5);
        var expectedSecondPrincipal = expectedRecalculatedInstallment - expectedSecondInterest;
        var expectedThirdBalance = 120000m - expectedSecondPrincipal;

        secondInstallment.IsGracePeriod.Should().BeFalse();
        secondInstallment.BalanceBefore.Should().Be(100000m);
        secondInstallment.Payment.InterestAmount.Should().BeApproximately(expectedSecondInterest, 0.001m);
        secondInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedRecalculatedInstallment, 0.001m);
        secondInstallment.Payment.PrincipalAmount.Should().BeApproximately(expectedSecondPrincipal, 0.001m);

        thirdInstallment.BalanceBefore.Should().BeApproximately(expectedThirdBalance, 0.001m);
        thirdInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedRecalculatedInstallment, 0.001m);
    }
}
