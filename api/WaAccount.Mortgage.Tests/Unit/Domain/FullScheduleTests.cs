using FluentAssertions;
using WaAccount.Mortgage.Domain;
using WaAccount.Mortgage.Tests.Integration;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class FullScheduleTests
{
    [Fact]
    public void RespectsSameDayEventPriority()
    {
        var context = ScheduleContextBuilder.Manually()
            .WithLoanTerms(12, 0, 15)
            .AddInterestRateChange(new DateTime(2023, 1, 10), 0.07m)
            .AddDisbursement(new DateTime(2023, 1, 10), 100000m)
            .AddDisbursement(new DateTime(2023, 2, 15), 10000m)
            .AddOverpayment(new DateTime(2023, 2, 15), 1500m)
            .AddInterestRateChange(new DateTime(2023, 2, 15), 0.065m)
            .Build();

        var generator = new ScheduleGenerator();
        var schedule = generator.Generate(context).Entries;

        schedule.Should().HaveCount(11);

        var firstInstallment = schedule.Single(entry => entry.InstallmentNumber == 1);
        var secondInstallment = schedule.Single(entry => entry.InstallmentNumber == 2);

        // Disbursement must be processed before installment due on the same day.
        firstInstallment.BalanceBefore.Should().Be(100000m);

        // Rate change is applied after the installment event on the same day.
        firstInstallment.AnnualInterestRate.Should().Be(0.07m);
        secondInstallment.AnnualInterestRate.Should().Be(0.065m);

        // Overpayment is applied after installment due on the same day.
        var sameDayDisbursement = 10000m;
        var sameDayOverpayment = 1500m;
        var balanceAfterFirstInstallment = firstInstallment.BalanceBefore + sameDayDisbursement - firstInstallment.Payment.PrincipalAmount;
        secondInstallment.BalanceBefore.Should().Be(balanceAfterFirstInstallment - sameDayOverpayment);

        firstInstallment.PaymentDate.Should().Be(new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc));
        secondInstallment.PaymentDate.Should().Be(new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void ComplexMortgageWorkflow_ReproducesExpectedInstallments()
    {
        var input = MortgageWorkflowTestData.CreateMortgageRequest;
        var wiborFrequencyMonths = (int)input.WiborFrequency;

        var loanStartDate = new DateTime(2023, 3, 22);
        var builder = ScheduleContextBuilder.Manually()
            .WithLoanTerms(input.TotalInstallments, input.GracePeriodMonths, input.InstallmentDay);

        for (var index = 0; index < MortgageWorkflowTestData.InterestRateChanges.Count; index++)
        {
            var effectiveDate = loanStartDate.AddMonths(index * wiborFrequencyMonths);
            var annualRate = MortgageWorkflowTestData.InterestRateChanges[index] + input.BankMargin;
            builder.AddInterestRateChange(effectiveDate, annualRate);
        }

        foreach (var disbursement in MortgageWorkflowTestData.Disbursements)
        {
            builder.AddDisbursement(disbursement.Date, disbursement.Amount);
        }

        foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
        {
            builder.AddOverpayment(overpayment.Date, overpayment.Amount);
        }

        var context = builder.Build();
        var generator = new ScheduleGenerator();
        var schedule = generator.Generate(context).Entries;

        schedule.Should().HaveCount(269);

        foreach (var expected in MortgageWorkflowTestData.ExpectedInstallments)
        {
            var actual = schedule.First(entry => entry.PaymentDate == expected.PaymentDate);

            actual.BalanceBefore.Should().BeApproximately(expected.BalanceBeforeInstallment, 0.001m);
            actual.Payment.InstallmentAmount.Should().BeApproximately(expected.InstallmentAmount, 0.001m);
            actual.Payment.InterestAmount.Should().BeApproximately(expected.InterestAmount, 0.001m);
            actual.Payment.PrincipalAmount.Should().BeApproximately(expected.PrincipalAmount, 0.001m);
        }

        var lastInstallment = schedule.Last();
        lastInstallment.PaymentDate.Should().Be(MortgageWorkflowTestData.LastInstallment.PaymentDate);
        lastInstallment.Payment.InstallmentAmount.Should().Be(MortgageWorkflowTestData.LastInstallment.InstallmentAmount);
    }
}
