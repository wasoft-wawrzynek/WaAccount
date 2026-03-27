using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class CreateScenarioEndpointTests
{
    [Fact]
    public async Task CreateScenario_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");

        var result = await functions.CreateScenario(
            HttpRequestFactory.CreateJson(new CreateScenarioRequest
            {
                Name = "Test",
                DisbursementIds = [1],
                OverpaymentIds = []
            }),
            mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task CreateScenario_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");
        var client = context.CreateClient("owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);

        var result = await functions.CreateScenario(
            HttpRequestFactory.CreateJson(new CreateScenarioRequest
            {
                Name = "Test",
                DisbursementIds = disbursements.Select(d => d.Id).ToList(),
                OverpaymentIds = []
            }),
            mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task CreateScenario_WhenNoDisbursementsSelected_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.CreateScenario(
            HttpRequestFactory.CreateJson(new CreateScenarioRequest
            {
                Name = "Test",
                DisbursementIds = [],
                OverpaymentIds = []
            }),
            mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("At least one disbursement must be selected for an alternative scenario.");
    }

    [Fact]
    public async Task CreateScenario_WithValidRequest_PersistsScenarioWithSchedule()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var disbursementIds = disbursements.Select(d => d.Id).ToList();

        var scenarioId = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "My Scenario",
            DisbursementIds = disbursementIds,
            OverpaymentIds = []
        });

        var scenarios = await client.GetScenariosAsync(mortgageId);
        scenarios.Should().ContainSingle(s => s.Id == scenarioId && s.Name == "My Scenario");
        scenarios.Single(s => s.Id == scenarioId).DisbursementIds.Should().BeEquivalentTo(disbursementIds);

        var comparison = await client.GetScenarioComparisonAsync(mortgageId, scenarioId);
        comparison.AltScenarioName.Should().Be("My Scenario");
        comparison.Rows.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateScenario_WithOverpayments_IncludesOverpaymentsInSchedule()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var disbursementIds = disbursements.Select(d => d.Id).ToList();

        var scenarioWithoutOverpayment = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "No Overpayment",
            DisbursementIds = disbursementIds,
            OverpaymentIds = []
        });

        var scenarioWithOverpayment = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "With Overpayment",
            DisbursementIds = disbursementIds,
            OverpaymentIds = [overpaymentId]
        });

        var comparisonWithout = await client.GetScenarioComparisonAsync(mortgageId, scenarioWithoutOverpayment);
        var comparisonWith = await client.GetScenarioComparisonAsync(mortgageId, scenarioWithOverpayment);

        comparisonWithout.Rows.Should().NotBeEmpty();
        comparisonWith.Rows.Should().NotBeEmpty();

        var lastRowWithout = comparisonWithout.Rows.Last();
        lastRowWithout.CostDifference.Should().BeGreaterThan(0,
            because: "alt without overpayment should cost more than main which has the overpayment");

        var lastRowWith = comparisonWith.Rows.Last();
        lastRowWith.CostDifference.Should().BeApproximately(0, 1,
            because: "alt with same overpayment as main should have negligible cost difference");
    }
}
