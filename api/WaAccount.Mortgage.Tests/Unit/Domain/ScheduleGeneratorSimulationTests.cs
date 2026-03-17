using FluentAssertions;
using WaAccount.Mortgage.Domain.ScheduleEngine.Simulation;
using WaAccount.Mortgage.Tests.Integration;

namespace WaAccount.Mortgage.Tests.Unit.Domain;

public class ScheduleGeneratorSimulationTests
{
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

        var schedule = generator.Generate(context)
            .OrderBy(entry => entry.InstallmentNumber)
            .ToList();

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
    public void Generate_ForSharedComplexWorkflow_ReproducesExpectedInstallments()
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
