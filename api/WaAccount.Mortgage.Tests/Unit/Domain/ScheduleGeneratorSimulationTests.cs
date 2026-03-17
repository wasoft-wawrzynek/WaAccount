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

        var builder = new ScheduleBuilder()
            .WithLoanStartDate(input.LoanStartDate)
            .WithLoanTerms(input.TotalInstallments, input.GracePeriodMonths, input.InstallmentDay)
            .WithBankMargin(input.BankMargin)
            .WithWiborFrequencyMonths((int)input.WiborFrequency)
            .WithInitialWiborRate(MortgageWorkflowTestData.InterestRateChanges[0]);

        foreach (var tranche in MortgageWorkflowTestData.TrancheDisbursements)
        {
            builder.AddDisbursement(tranche.Date, tranche.Amount);
        }

        foreach (var wiborRate in MortgageWorkflowTestData.InterestRateChanges.Skip(1))
        {
            builder.AddNextInterestRateChange(wiborRate);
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
}
