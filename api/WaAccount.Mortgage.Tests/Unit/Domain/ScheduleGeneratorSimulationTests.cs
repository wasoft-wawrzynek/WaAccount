using FluentAssertions;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;
using WaAccount.Mortgage.Tests.Integration;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class ScheduleGeneratorSimulationTests
{
    [Fact]
    public void Generate_RespectsSameDayEventPriority()
    {
        var context = new ScheduleBuilder()
            .WithLoanTerms(12, 0, 15)
            .AddInterestRateChange(new DateTime(2023, 1, 10), 0.07m)
            .AddDisbursement(new DateTime(2023, 1, 10), 100000m)
            .AddDisbursement(new DateTime(2023, 2, 15), 10000m)
            .AddOverpayment(new DateTime(2023, 2, 15), 1500m)
            .AddInterestRateChange(new DateTime(2023, 2, 15), 0.065m)
            .Build();

        var generator = new ScheduleGenerator();
        var schedule = generator.Generate(context);

        schedule.Should().HaveCount(11);

        var firstInstallment = schedule.Single(entry => entry.InstallmentNumber == 1);
        var secondInstallment = schedule.Single(entry => entry.InstallmentNumber == 2);

        // Disbursement must be processed before installment due on the same day.
        firstInstallment.TrancheAmount.Should().Be(110000m);
        firstInstallment.OutstandingPrincipal.Should().Be(100000m);

        // Rate change is applied after the installment event on the same day.
        firstInstallment.AnnualInterestRate.Should().Be(0.07m);
        secondInstallment.AnnualInterestRate.Should().Be(0.065m);

        // Overpayment is applied after installment due on the same day.
        var sameDayDisbursement = 10000m;
        var sameDayOverpayment = 1500m;
        var balanceAfterFirstInstallment = firstInstallment.OutstandingPrincipal + sameDayDisbursement - firstInstallment.PrincipalAmount;
        secondInstallment.OutstandingPrincipal.Should().Be(balanceAfterFirstInstallment - sameDayOverpayment);

        firstInstallment.PaymentDate.Should().Be(new DateTime(2023, 2, 15, 0, 0, 0, DateTimeKind.Utc));
        secondInstallment.PaymentDate.Should().Be(new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Generate_ForComplexMortgageWorkflow_ReproducesExpectedInstallments()
    {
        var input = MortgageWorkflowTestData.CreateMortgageRequest;
        var wiborFrequencyMonths = (int)input.WiborFrequency;

        var builder = new ScheduleBuilder()
            .WithLoanTerms(input.TotalInstallments, input.GracePeriodMonths, input.InstallmentDay);

        for (var index = 0; index < MortgageWorkflowTestData.InterestRateChanges.Count; index++)
        {
            var effectiveDate = input.LoanStartDate.AddMonths(index * wiborFrequencyMonths);
            var annualRate = MortgageWorkflowTestData.InterestRateChanges[index] + input.BankMargin;
            builder.AddInterestRateChange(effectiveDate, annualRate);
        }

        foreach (var tranche in MortgageWorkflowTestData.TrancheDisbursements)
        {
            builder.AddDisbursement(tranche.Date, tranche.Amount);
        }

        foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
        {
            builder.AddOverpayment(overpayment.Date, overpayment.Amount);
        }

        var context = builder.Build();
        var generator = new ScheduleGenerator();
        var schedule = generator.Generate(context);

        schedule.Should().HaveCount(269);

        foreach (var expected in MortgageWorkflowTestData.ExpectedInstallments)
        {
            var actual = schedule.First(entry => entry.PaymentDate == expected.PaymentDate);

            actual.OutstandingPrincipal.Should().BeApproximately(expected.BalanceBeforeInstallment, 0.001m);
            actual.InstallmentAmount.Should().BeApproximately(expected.InstallmentAmount, 0.001m);
            actual.InterestAmount.Should().BeApproximately(expected.InterestAmount, 0.001m);
            actual.PrincipalAmount.Should().BeApproximately(expected.PrincipalAmount, 0.001m);
        }

        var lastInstallment = schedule.Last();
        lastInstallment.PaymentDate.Should().Be(MortgageWorkflowTestData.LastInstallment.PaymentDate);
        lastInstallment.InstallmentAmount.Should().Be(MortgageWorkflowTestData.LastInstallment.InstallmentAmount);
    }

    [Fact]
    public void Generate_ForComplexWorkflow_ReproducesExpectedInstallments()
    {
        var input = MortgageWorkflowTestData.CreateMortgageRequest;
        var wiborFrequencyMonths = (int)input.WiborFrequency;

        var builder = new ScheduleBuilder()
            .WithLoanTerms(input.TotalInstallments, input.GracePeriodMonths, input.InstallmentDay)
            .AddInterestRateChange(input.LoanStartDate, MortgageWorkflowTestData.InterestRateChanges[0] + input.BankMargin);

        foreach (var action in MortgageWorkflowTestData.ChronologicalActions)
        {
            switch (action.Type)
            {
                case MortgageWorkflowActionType.TrancheDisbursement:
                    var tranche = MortgageWorkflowTestData.TrancheDisbursements[action.Index];
                    builder.AddDisbursement(tranche.Date, tranche.Amount);
                    break;
                case MortgageWorkflowActionType.InterestRateChange:
                    var effectiveDate = input.LoanStartDate.AddMonths(action.Index * wiborFrequencyMonths);
                    var annualRate = MortgageWorkflowTestData.InterestRateChanges[action.Index] + input.BankMargin;
                    builder.AddInterestRateChange(effectiveDate, annualRate);
                    break;
                case MortgageWorkflowActionType.Overpayment:
                    var overpayment = MortgageWorkflowTestData.Overpayments[action.Index];
                    builder.AddOverpayment(overpayment.Date, overpayment.Amount);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(action.Type), action.Type, null);
            }
        }

        var context = builder.Build();
        var generator = new ScheduleGenerator();
        var entries = generator.Generate(context);

        entries.Should().HaveCount(269);

        foreach (var expected in MortgageWorkflowTestData.ExpectedInstallments)
        {
            var actual = entries.First(entry => entry.PaymentDate == expected.PaymentDate);

            actual.OutstandingPrincipal.Should().BeApproximately(expected.BalanceBeforeInstallment, 0.001m);
            actual.InstallmentAmount.Should().BeApproximately(expected.InstallmentAmount, 0.001m);
            actual.InterestAmount.Should().BeApproximately(expected.InterestAmount, 0.001m);
            actual.PrincipalAmount.Should().BeApproximately(expected.PrincipalAmount, 0.001m);
        }

        var lastInstallment = entries.Last();
        lastInstallment.PaymentDate.Should().Be(MortgageWorkflowTestData.LastInstallment.PaymentDate);
        lastInstallment.InstallmentAmount.Should().Be(MortgageWorkflowTestData.LastInstallment.InstallmentAmount);
    }
}
