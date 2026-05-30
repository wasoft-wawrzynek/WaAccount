using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class GetMortgageStatsEndpointTests
{
    [Fact]
    public async Task GetMortgageStats_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Timeline.Functions;

        var result = await functions.GetMortgageStats(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMortgageStats_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var functions = ownerContext.Timeline.Functions;

        var result = await functions.GetMortgageStats(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMortgageStats_ReturnsExpectedCalculatedValues()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("integration-user");
        var mortgageClient = ownerContext.Mortgages;
        var disbursementClient = ownerContext.Disbursements;
        var rateClient = ownerContext.Rates;
        var overpaymentClient = ownerContext.Overpayments;
        var timelineClient = ownerContext.Timeline;

        var mortgageId = await mortgageClient.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var trancheIdsByAmount = (await disbursementClient.GetDisbursementsAsync(mortgageId)).ToDictionary(t => t.Amount, t => t.Id);

        foreach (var tranche in MortgageWorkflowTestData.Disbursements)
        {
            var trancheId = trancheIdsByAmount[tranche.Amount];
            await disbursementClient.SetDisbursementDateAsync(mortgageId, trancheId, tranche.Date);
        }

        await rateClient.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, MortgageWorkflowTestData.InterestRateChanges);

        foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
        {
            await overpaymentClient.AddOverpaymentAsync(mortgageId, overpayment.Date, overpayment.Amount);
        }

        var timeline = await timelineClient.GetMortgageTimelineAsync(mortgageId);
        var stats = await timelineClient.GetMortgageStatsAsync(mortgageId);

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

