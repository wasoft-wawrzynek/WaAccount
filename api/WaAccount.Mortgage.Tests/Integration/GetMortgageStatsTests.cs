using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetMortgageStatsTests
{
    [Fact]
    public async Task GetMortgageStats_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");

        var result = await functions.GetMortgageStats(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetMortgageStats_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var result = await functions.GetMortgageStats(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMortgageStats_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.GetMortgageStats(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMortgageStats_ReturnsExpectedCalculatedValues()
    {
        await using var testContext = TestContext.Create();
        var client = testContext.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var trancheIdsByAmount = (await client.GetDisbursementsAsync(mortgageId)).ToDictionary(t => t.Amount, t => t.Id);

        foreach (var tranche in MortgageWorkflowTestData.Disbursements)
        {
            var trancheId = trancheIdsByAmount[tranche.Amount];
            await client.SetDisbursementDateAsync(mortgageId, trancheId, tranche.Date);
        }

        await client.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, MortgageWorkflowTestData.InterestRateChanges);

        foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
        {
            await client.AddOverpaymentAsync(mortgageId, overpayment.Date, overpayment.Amount);
        }

        var timeline = await client.GetMortgageTimelineAsync(mortgageId);
        var stats = await client.GetMortgageStatsAsync(mortgageId);

        VerifyStatsFromTimeline(stats, timeline);
    }

    private static void VerifyStatsFromTimeline(MortgageStats stats, MortgageTimeline timeline)
    {
        var today = DateTime.Today;
        var installmentEvents = timeline.Events.OfType<InstallmentTimelineEvent>().ToList();
        var overpaymentEvents = timeline.Events.OfType<OverpaymentTimelineEvent>().ToList();
        var disbursementEvents = timeline.Events.OfType<DisbursementTimelineEvent>().ToList();

        var installmentsAsOfToday = installmentEvents.Where(e => e.Date.Date <= today).ToList();
        var overpaymentsAsOfToday = overpaymentEvents.Where(e => e.Date.Date <= today).ToList();
        var disbursedAsOfToday = disbursementEvents.Where(e => e.Date.Date <= today).Sum(e => e.Amount);

        var expectedCurrentBalance = Math.Max(0m,
            disbursedAsOfToday -
            installmentsAsOfToday.Sum(e => e.PrincipalAmount) -
            overpaymentsAsOfToday.Sum(e => e.PrincipalReduction));

        var expectedCurrentInstallmentsPrincipal = installmentsAsOfToday.Sum(e => e.PrincipalAmount);
        var expectedCurrentInstallmentsInterest = installmentsAsOfToday.Sum(e => e.InterestAmount);
        var expectedCurrentInstallmentsTotal = installmentsAsOfToday.Sum(e => e.InstallmentAmount);

        var expectedPredictedInstallmentsPrincipal = installmentEvents.Sum(e => e.PrincipalAmount);
        var expectedPredictedInstallmentsInterest = installmentEvents.Sum(e => e.InterestAmount);
        var expectedPredictedInstallmentsTotal = installmentEvents.Sum(e => e.InstallmentAmount);

        var expectedCurrentOverpaymentsPrincipal = overpaymentEvents.Sum(e => e.PrincipalReduction);
        var expectedCurrentOverpaymentsInterest = overpaymentEvents.Sum(e => e.AccruedInterest);
        var expectedCurrentOverpaymentsTotal = overpaymentEvents.Sum(e => e.Amount);

        var expectedPrincipalPaid = installmentsAsOfToday.Sum(e => e.PrincipalAmount) + overpaymentsAsOfToday.Sum(e => e.PrincipalReduction);
        var expectedTotalPlannedPrincipal = disbursementEvents.Sum(e => e.Amount) + timeline.PendingDisbursements.Sum(e => e.Amount);
        var expectedPrincipalPaidPercentage = expectedTotalPlannedPrincipal == 0m
            ? 0m
            : Math.Round(expectedPrincipalPaid / expectedTotalPlannedPrincipal * 100m, 2);

        var expectedInstallmentsPaidPercentage = timeline.TotalInstallments == 0
            ? 0m
            : Math.Round((decimal)installmentsAsOfToday.Count / timeline.TotalInstallments * 100m, 2);

        stats.Costs.CurrentBalance.Should().Be(expectedCurrentBalance);

        stats.Costs.CurrentInstallments.Principal.Should().Be(expectedCurrentInstallmentsPrincipal);
        stats.Costs.CurrentInstallments.Interest.Should().Be(expectedCurrentInstallmentsInterest);
        stats.Costs.CurrentInstallments.Total.Should().Be(expectedCurrentInstallmentsTotal);

        stats.Costs.PredictedInstallments.Principal.Should().Be(expectedPredictedInstallmentsPrincipal);
        stats.Costs.PredictedInstallments.Interest.Should().Be(expectedPredictedInstallmentsInterest);
        stats.Costs.PredictedInstallments.Total.Should().Be(expectedPredictedInstallmentsTotal);

        stats.Costs.CurrentOverpayments.Principal.Should().Be(expectedCurrentOverpaymentsPrincipal);
        stats.Costs.CurrentOverpayments.Interest.Should().Be(expectedCurrentOverpaymentsInterest);
        stats.Costs.CurrentOverpayments.Total.Should().Be(expectedCurrentOverpaymentsTotal);

        stats.Costs.PredictedTotal.Principal.Should().Be(expectedCurrentOverpaymentsPrincipal + expectedPredictedInstallmentsPrincipal);
        stats.Costs.PredictedTotal.Interest.Should().Be(expectedCurrentOverpaymentsInterest + expectedPredictedInstallmentsInterest);
        stats.Costs.PredictedTotal.Total.Should().Be(expectedCurrentOverpaymentsTotal + expectedPredictedInstallmentsTotal);

        stats.Progress.InstallmentsPaid.Should().Be(installmentsAsOfToday.Count);
        stats.Progress.InstallmentsTotal.Should().Be(timeline.TotalInstallments);
        stats.Progress.InstallmentsProgress.Should().Be(expectedInstallmentsPaidPercentage);
        stats.Progress.PrincipalPaid.Should().Be(expectedPrincipalPaid);
        stats.Progress.PrincipalTotal.Should().Be(expectedTotalPlannedPrincipal);
        stats.Progress.PrincipalProgress.Should().Be(expectedPrincipalPaidPercentage);
    }
}
