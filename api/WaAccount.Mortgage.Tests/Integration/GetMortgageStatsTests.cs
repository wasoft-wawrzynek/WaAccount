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

        var expectedTotalCostAsOfToday = installmentsAsOfToday.Sum(e => e.InstallmentAmount) + overpaymentsAsOfToday.Sum(e => e.Amount);
        var expectedCurrentBalance = Math.Max(0m,
            disbursedAsOfToday -
            installmentsAsOfToday.Sum(e => e.PrincipalAmount) -
            overpaymentsAsOfToday.Sum(e => e.PrincipalReduction));
        var expectedInterestAsOfToday = installmentsAsOfToday.Sum(e => e.InterestAmount) + overpaymentsAsOfToday.Sum(e => e.AccruedInterest);

        var expectedTotalInstallmentsCost = installmentEvents.Sum(e => e.InstallmentAmount);
        var expectedTotalOverpaymentsCost = overpaymentEvents.Sum(e => e.Amount);
        var expectedTotalInterest = installmentEvents.Sum(e => e.InterestAmount) + overpaymentEvents.Sum(e => e.AccruedInterest);

        var expectedPrincipalPaid = installmentsAsOfToday.Sum(e => e.PrincipalAmount) + overpaymentsAsOfToday.Sum(e => e.PrincipalReduction);
        var expectedTotalPlannedPrincipal = disbursementEvents.Sum(e => e.Amount) + timeline.PendingDisbursements.Sum(e => e.Amount);
        var expectedPrincipalPaidPercentage = expectedTotalPlannedPrincipal == 0m
            ? 0m
            : Math.Round(expectedPrincipalPaid / expectedTotalPlannedPrincipal * 100m, 2);

        var expectedInstallmentsPaidPercentage = timeline.TotalInstallments == 0
            ? 0m
            : Math.Round((decimal)installmentsAsOfToday.Count / timeline.TotalInstallments * 100m, 2);

        stats.AsOfToday.TotalCost.Should().Be(expectedTotalCostAsOfToday);
        stats.AsOfToday.CurrentBalance.Should().Be(expectedCurrentBalance);
        stats.AsOfToday.TotalInterestPaid.Should().Be(expectedInterestAsOfToday);

        stats.Forecast.TotalInstallmentsCost.Should().Be(expectedTotalInstallmentsCost);
        stats.Forecast.TotalOverpaymentsCost.Should().Be(expectedTotalOverpaymentsCost);
        stats.Forecast.TotalPredictedCost.Should().Be(expectedTotalInstallmentsCost + expectedTotalOverpaymentsCost);
        stats.Forecast.TotalInterest.Should().Be(expectedTotalInterest);

        stats.Progress.InstallmentsPaidCount.Should().Be(installmentsAsOfToday.Count);
        stats.Progress.InstallmentsTotalCount.Should().Be(timeline.TotalInstallments);
        stats.Progress.InstallmentsPaidPercentage.Should().Be(expectedInstallmentsPaidPercentage);
        stats.Progress.PrincipalPaid.Should().Be(expectedPrincipalPaid);
        stats.Progress.TotalPlannedPrincipal.Should().Be(expectedTotalPlannedPrincipal);
        stats.Progress.PrincipalPaidPercentage.Should().Be(expectedPrincipalPaidPercentage);

        stats.Overpayments.TotalAmount.Should().Be(overpaymentsAsOfToday.Sum(e => e.Amount));
        stats.Overpayments.InterestPart.Should().Be(overpaymentsAsOfToday.Sum(e => e.AccruedInterest));
        stats.Overpayments.PrincipalPart.Should().Be(overpaymentsAsOfToday.Sum(e => e.PrincipalReduction));
    }
}
