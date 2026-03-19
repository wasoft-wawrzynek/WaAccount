using FluentAssertions;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Helpers;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class OverpaymentTests
{
    [Fact]
    public void OverpaymentOnInstallmentDay_RecalculatesOnlyFutureInstallments()
    {
        var annualRate = 0.12m;
        var disbursementDate = new DateTime(2023, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        var firstPaymentDate = new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc);

        var context = ScheduleContextBuilder.Manually()
            .WithLoanTerms(6, 0, 15)
            .AddInterestRateChange(disbursementDate, annualRate)
            .AddDisbursement(disbursementDate, 100000m)
            .AddOverpayment(firstPaymentDate, 2000m)
            .Build();

        var schedule = new ScheduleGenerator().Generate(context);

        var firstInstallment = schedule.Single(entry => entry.InstallmentNumber == 1);
        var secondInstallment = schedule.Single(entry => entry.InstallmentNumber == 2);
        var thirdInstallment = schedule.Single(entry => entry.InstallmentNumber == 3);

        var expectedFirstInstallment = ScheduleHelper.CalculateAnnuityInstallment(100000m, annualRate, 6);
        var expectedSecondBalance = 100000m - firstInstallment.Payment.PrincipalAmount - 2000m;
        var expectedRecalculatedInstallment = ScheduleHelper.CalculateAnnuityInstallment(expectedSecondBalance, annualRate, 5);

        firstInstallment.PaymentDate.Should().Be(firstPaymentDate);
        firstInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedFirstInstallment, 0.001m);

        secondInstallment.BalanceBefore.Should().BeApproximately(expectedSecondBalance, 0.001m);
        secondInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedRecalculatedInstallment, 0.001m);
        thirdInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedRecalculatedInstallment, 0.001m);
    }

    [Fact]
    public void OverpaymentMidPeriod_SettlesAccruedInterestAndRestartsTheInstallmentPeriod()
    {
        var annualRate = 0.12m;
        var disbursementDate = new DateTime(2023, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        var firstPaymentDate = new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc);
        var overpaymentDate = new DateTime(2023, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var secondPaymentDate = new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var context = ScheduleContextBuilder.Manually()
            .WithLoanTerms(6, 0, 15)
            .AddInterestRateChange(disbursementDate, annualRate)
            .AddDisbursement(disbursementDate, 100000m)
            .AddOverpayment(overpaymentDate, 2000m)
            .Build();

        var schedule = new ScheduleGenerator().Generate(context);

        var firstInstallment = schedule.Single(entry => entry.InstallmentNumber == 1);
        var secondInstallment = schedule.Single(entry => entry.InstallmentNumber == 2);
        var thirdInstallment = schedule.Single(entry => entry.InstallmentNumber == 3);

        var balanceAfterFirstInstallment = 100000m - firstInstallment.Payment.PrincipalAmount;
        var interestSettledByOverpayment = ScheduleHelper.CalculateInterest(balanceAfterFirstInstallment, annualRate, firstPaymentDate, overpaymentDate);
        var principalReduction = 2000m - interestSettledByOverpayment;
        var expectedSecondBalance = balanceAfterFirstInstallment - principalReduction;
        var expectedSecondInstallment = ScheduleHelper.CalculateAnnuityInstallment(expectedSecondBalance, annualRate, 5);
        var expectedSecondInterest = ScheduleHelper.CalculateInterest(expectedSecondBalance, annualRate, overpaymentDate, secondPaymentDate);
        var expectedThirdBalance = expectedSecondBalance - (expectedSecondInstallment - expectedSecondInterest);

        secondInstallment.PaymentDate.Should().Be(secondPaymentDate);
        secondInstallment.DaysInPeriod.Should().Be(14);
        secondInstallment.BalanceBefore.Should().BeApproximately(expectedSecondBalance, 0.001m);
        secondInstallment.Payment.InterestAmount.Should().BeApproximately(expectedSecondInterest, 0.001m);
        secondInstallment.Payment.InstallmentAmount.Should().BeApproximately(expectedSecondInstallment, 0.001m);

        thirdInstallment.BalanceBefore.Should().BeApproximately(expectedThirdBalance, 0.001m);
    }
}
