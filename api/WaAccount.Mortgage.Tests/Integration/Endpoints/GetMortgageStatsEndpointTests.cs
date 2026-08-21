using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Queries;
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

    [Fact]
    public async Task GetMortgageStats_WhenOverpaymentIsRegisteredNearNextInstallment_ReturnsOverpaymentRegisteredTrue()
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

        var timeline = await timelineClient.GetMortgageTimelineAsync(mortgageId);
        var today = DateTime.UtcNow.Date;
        var nextInstallmentEvent = timeline.Events.OfType<InstallmentTimelineEvent>().FirstOrDefault(e => e.Date.Date > today && e.InstallmentAmount > 0);
        
        nextInstallmentEvent.Should().NotBeNull();
        var overpaymentDate = nextInstallmentEvent!.Date.AddDays(2); // Within 7 days

        await overpaymentClient.AddOverpaymentAsync(mortgageId, overpaymentDate, 5000m);

        var stats = await timelineClient.GetMortgageStatsAsync(mortgageId);
        
        stats.NextInstallment.OverpaymentRegistered.Should().BeTrue();
    }

    [Fact]
    public async Task GetMortgageStats_WhenTargetMonthlyPaymentIsSet_UsesRoundedSuggestedOverpayment()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("integration-user");
        var mortgageClient = ownerContext.Mortgages;
        var disbursementClient = ownerContext.Disbursements;
        var rateClient = ownerContext.Rates;
        var mortgageFunctions = ownerContext.Mortgages.Functions;

        var mortgageId = await mortgageClient.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var trancheIdsByAmount = (await disbursementClient.GetDisbursementsAsync(mortgageId)).ToDictionary(t => t.Amount, t => t.Id);
        foreach (var tranche in MortgageWorkflowTestData.Disbursements)
        {
            var trancheId = trancheIdsByAmount[tranche.Amount];
            await disbursementClient.SetDisbursementDateAsync(mortgageId, trancheId, tranche.Date);
        }

        await rateClient.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, MortgageWorkflowTestData.InterestRateChanges);

        const decimal targetMonthlyPayment = 8000m;
        await mortgageFunctions.UpdateSettings(HttpRequestFactory.CreateJson(new UpdateMortgageSettingsRequest { TargetMonthlyPayment = targetMonthlyPayment }), mortgageId);

        var result = await ownerContext.Timeline.Functions.GetMortgageStats(HttpRequestFactory.Create(), mortgageId);

        var stats = ((OkObjectResult)result).Value.Should().BeOfType<MortgageStats>().Subject;
        var expectedSuggestedOverpayment = Math.Round(Math.Max(0m, targetMonthlyPayment - stats.NextInstallment.Amount) / 10m, MidpointRounding.AwayFromZero) * 10m;

        stats.NextInstallment.SuggestedOverpayment.Should().Be(expectedSuggestedOverpayment);
    }

    private static void VerifyStatsFromTimeline(MortgageStats stats, MortgageTimeline timeline)
    {
        var today = DateTime.UtcNow.Date;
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

        var expectedCurrentOverpaymentsPrincipal = overpaymentsAsOfToday.Sum(e => e.PrincipalReduction);
        var expectedCurrentOverpaymentsInterest = overpaymentsAsOfToday.Sum(e => e.AccruedInterest);
        var expectedCurrentOverpaymentsTotal = overpaymentsAsOfToday.Sum(e => e.Amount);

        var expectedPrincipalPaid = expectedCurrentInstallmentsPrincipal + expectedCurrentOverpaymentsPrincipal;
        var expectedTotalPlannedPrincipal = disbursementEvents.Sum(e => e.Amount) + timeline.PendingDisbursements.Sum(e => e.Amount);
        var expectedPrincipalPaidPercentage = expectedTotalPlannedPrincipal == 0m
            ? 0m
            : Math.Round(expectedPrincipalPaid / expectedTotalPlannedPrincipal * 100m, 2);

        var expectedInstallmentsPaidPercentage = timeline.TotalInstallments == 0
            ? 0m
            : Math.Round((decimal)installmentsAsOfToday.Count / timeline.TotalInstallments * 100m, 2);

        stats.CurrentBalance.Should().Be(expectedCurrentBalance);

        stats.PaymentsToDate.Installments.Principal.Should().Be(expectedCurrentInstallmentsPrincipal);
        stats.PaymentsToDate.Installments.Interest.Should().Be(expectedCurrentInstallmentsInterest);
        stats.PaymentsToDate.Installments.Total.Should().Be(expectedCurrentInstallmentsTotal);

        stats.PaymentsToDate.Overpayments.Principal.Should().Be(expectedCurrentOverpaymentsPrincipal);
        stats.PaymentsToDate.Overpayments.Interest.Should().Be(expectedCurrentOverpaymentsInterest);
        stats.PaymentsToDate.Overpayments.Total.Should().Be(expectedCurrentOverpaymentsTotal);

        stats.Progress.Installments.Paid.Should().Be(installmentsAsOfToday.Count);
        stats.Progress.Installments.Total.Should().Be(timeline.TotalInstallments);
        stats.Progress.Installments.Percentage.Should().Be(expectedInstallmentsPaidPercentage);
        
        stats.Progress.Principal.Paid.Should().Be(expectedPrincipalPaid);
        stats.Progress.Principal.Total.Should().Be(expectedTotalPlannedPrincipal);
        stats.Progress.Principal.Percentage.Should().Be(expectedPrincipalPaidPercentage);

        var nextInstallmentEvent = installmentEvents.FirstOrDefault(e => e.Date.Date > today && e.InstallmentAmount > 0);
        stats.NextInstallment.Amount.Should().Be(nextInstallmentEvent?.InstallmentAmount ?? 0m);

        bool expectedOverpaymentRegistered = false;
        if (nextInstallmentEvent != null)
        {
            var maxScanDate = nextInstallmentEvent.Date.Date.AddDays(7);
            expectedOverpaymentRegistered = overpaymentEvents.Any(o => o.Date.Date >= nextInstallmentEvent.Date.Date && o.Date.Date <= maxScanDate);
        }
        stats.NextInstallment.OverpaymentRegistered.Should().Be(expectedOverpaymentRegistered);
    }
}