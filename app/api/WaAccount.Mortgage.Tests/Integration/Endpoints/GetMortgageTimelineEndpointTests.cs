using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Tests.Integration.TestInfrastructure.Clients;
using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class GetMortgageTimelineEndpointTests
{
    [Fact]
    public async Task GetMortgageTimeline_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Timeline.Functions;

        var result = await functions.GetMortgageTimeline(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMortgageTimeline_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var functions = ownerContext.Timeline.Functions;

        var result = await functions.GetMortgageTimeline(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task BuildExtendedMortgageTimeline_Chronologically_SetsUpInstallmentsCorrectly()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("integration-user");
        var mortgageClient = ownerContext.Mortgages;
        var disbursementClient = ownerContext.Disbursements;
        var rateClient = ownerContext.Rates;
        var overpaymentClient = ownerContext.Overpayments;
        var timelineClient = ownerContext.Timeline;

        var mortgageId = await mortgageClient.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await disbursementClient.GetDisbursementsAsync(mortgageId);

        foreach (var action in MortgageWorkflowTestData.ChronologicalActions)
        {
            await ApplyAction(disbursementClient, rateClient, overpaymentClient, mortgageId, disbursements, action);
        }

        var timeline = await timelineClient.GetMortgageTimelineAsync(mortgageId);
        await VerifyTimeline(timeline);
    }

    [Fact]
    public async Task BuildExtendedMortgageTimeline_ByType_SetsUpInstallmentsCorrectly()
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
        await VerifyTimeline(timeline);
    }

    private static async Task VerifyTimeline(MortgageTimeline timeline)
    {
        VerifyInstallments(timeline);
        VerifyDisbursements(timeline);
        VerifyRateChanges(timeline);
        VerifyOverpayments(timeline);
    }

    private static void VerifyInstallments(MortgageTimeline timeline)
    {
        var installmentEvents = timeline.Events
            .OfType<InstallmentTimelineEvent>()
            .ToDictionary(e => e.Date);

        foreach (var expected in MortgageWorkflowTestData.ExpectedInstallments)
        {
            installmentEvents.Should().ContainKey(expected.PaymentDate,
                because: $"installment on {expected.PaymentDate:yyyy-MM-dd} should be in the timeline");

            var actual = installmentEvents[expected.PaymentDate];
            actual.InstallmentAmount.Should().BeApproximately(expected.InstallmentAmount, 0.01m,
                because: $"installment amount on {expected.PaymentDate:yyyy-MM-dd}");
            actual.InterestAmount.Should().BeApproximately(expected.InterestAmount, 0.01m,
                because: $"interest amount on {expected.PaymentDate:yyyy-MM-dd}");
            actual.PrincipalAmount.Should().BeApproximately(expected.PrincipalAmount, 0.01m,
                because: $"principal amount on {expected.PaymentDate:yyyy-MM-dd}");
            actual.BalanceBefore.Should().BeApproximately(expected.BalanceBeforeInstallment, 0.01m,
                because: $"balance before on {expected.PaymentDate:yyyy-MM-dd}");
            actual.IsGracePeriod.Should().Be(expected.PrincipalAmount == 0m,
                because: $"grace period flag on {expected.PaymentDate:yyyy-MM-dd}");
        }

        var lastInstallment = MortgageWorkflowTestData.LastInstallment;
        installmentEvents.Should().ContainKey(lastInstallment.PaymentDate,
            because: "last installment should be in the timeline");
        installmentEvents[lastInstallment.PaymentDate].InstallmentAmount
            .Should().BeApproximately(lastInstallment.InstallmentAmount, 0.01m,
                because: "last installment amount");
    }

    private static void VerifyDisbursements(MortgageTimeline timeline)
    {
        var disbursementEvents = timeline.Events.OfType<DisbursementTimelineEvent>().ToList();
        disbursementEvents.Should().HaveCount(MortgageWorkflowTestData.Disbursements.Count);

        foreach (var expected in MortgageWorkflowTestData.Disbursements)
        {
            disbursementEvents.Should().ContainSingle(
                e => e.Date == expected.Date && e.Amount == expected.Amount,
                because: $"disbursement of {expected.Amount} on {expected.Date:yyyy-MM-dd} should be in the timeline");
        }
    }

    private static void VerifyRateChanges(MortgageTimeline timeline)
    {
        var actualRateChangeEvents = timeline.Events
            .OfType<RateChangeTimelineEvent>()
            .Where(e => e.NewWiborRate.HasValue)
            .OrderBy(e => e.Date)
            .ToList();

        actualRateChangeEvents.Should().HaveCount(MortgageWorkflowTestData.InterestRateChanges.Count);

        for (var i = 0; i < MortgageWorkflowTestData.InterestRateChanges.Count; i++)
        {
            var expectedDate = MortgageWorkflowTestData.InitialRateDate.AddMonths(6 * i);
            actualRateChangeEvents[i].Date.Should().Be(expectedDate,
                because: $"rate change {i} should be on {expectedDate:yyyy-MM-dd}");
            actualRateChangeEvents[i].NewWiborRate.Should().BeApproximately(MortgageWorkflowTestData.InterestRateChanges[i], 0.0001m,
                because: $"wibor rate for rate change {i} on {expectedDate:yyyy-MM-dd}");
        }
    }

    private static void VerifyOverpayments(MortgageTimeline timeline)
    {
        var overpaymentEvents = timeline.Events.OfType<OverpaymentTimelineEvent>().ToList();
        overpaymentEvents.Should().HaveCount(MortgageWorkflowTestData.Overpayments.Count);

        foreach (var expected in MortgageWorkflowTestData.Overpayments)
        {
            overpaymentEvents.Should().ContainSingle(
                e => e.Date == expected.Date && e.Amount == expected.Amount,
                because: $"overpayment of {expected.Amount} on {expected.Date:yyyy-MM-dd} should be in the timeline");
        }
    }

    private static async Task RecordDisbursement(DisbursementClient client, int mortgageId, int index, IEnumerable<Dto.Disbursement> disbursementDtos)
    {
        var disbursement = MortgageWorkflowTestData.Disbursements[index];
        var disbursementId = disbursementDtos.Single(t => t.Amount == disbursement.Amount).Id;
        await client.SetDisbursementDateAsync(mortgageId, disbursementId, disbursement.Date);
    }

    private static async Task AddOverpayment(OverpaymentClient client, int mortgageId, int index)
    {
        await client.AddOverpaymentAsync(mortgageId, MortgageWorkflowTestData.Overpayments[index].Date, MortgageWorkflowTestData.Overpayments[index].Amount);
    }

    private static async Task AddInterestRateChange(RateClient client, int mortgageId, int index)
    {
        var rates = MortgageWorkflowTestData.InterestRateChanges.Take(index + 1).ToList();
        await client.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, rates);
    }

    private static async Task ApplyAction(DisbursementClient disbursementClient, RateClient rateClient, OverpaymentClient overpaymentClient, int mortgageId, IEnumerable<Dto.Disbursement> disbursementDtos, MortgageWorkflowAction action)
    {
        switch (action.Type)
        {
            case MortgageWorkflowActionType.Disbursement:
                await RecordDisbursement(disbursementClient, mortgageId, action.Index, disbursementDtos);
                break;
            case MortgageWorkflowActionType.InterestRateChange:
                await AddInterestRateChange(rateClient, mortgageId, action.Index);
                break;
            case MortgageWorkflowActionType.Overpayment:
                await AddOverpayment(overpaymentClient, mortgageId, action.Index);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action.Type), action.Type, null);
        }
    }
}

