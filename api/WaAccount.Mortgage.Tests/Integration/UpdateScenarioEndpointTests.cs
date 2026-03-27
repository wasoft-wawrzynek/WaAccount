using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class UpdateScenarioEndpointTests
{
    [Fact]
    public async Task UpdateScenario_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");
        var functions = context.CreateMortgageFunctions(null);

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var disbursementIds = disbursements.Select(d => d.Id).ToList();

        var scenarioId = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "Test",
            DisbursementIds = disbursementIds,
            OverpaymentIds = []
        });

        var result = await functions.UpdateScenario(
            HttpRequestFactory.CreateJson(new UpdateScenarioRequest
            {
                Name = "Updated",
                DisbursementIds = disbursementIds,
                OverpaymentIds = []
            }),
            mortgageId,
            scenarioId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task UpdateScenario_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var disbursementIds = disbursements.Select(d => d.Id).ToList();

        var scenarioId = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "Test",
            DisbursementIds = disbursementIds,
            OverpaymentIds = []
        });

        var anotherUserFunctions = context.CreateMortgageFunctions("another-user");
        var result = await anotherUserFunctions.UpdateScenario(
            HttpRequestFactory.CreateJson(new UpdateScenarioRequest
            {
                Name = "Updated",
                DisbursementIds = disbursementIds,
                OverpaymentIds = []
            }),
            mortgageId,
            scenarioId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task UpdateScenario_WhenNoDisbursementsSelected_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);

        var scenarioId = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "Test",
            DisbursementIds = disbursements.Select(d => d.Id).ToList(),
            OverpaymentIds = []
        });

        var functions = context.CreateMortgageFunctions("owner-user");
        var result = await functions.UpdateScenario(
            HttpRequestFactory.CreateJson(new UpdateScenarioRequest
            {
                Name = "Updated",
                DisbursementIds = [],
                OverpaymentIds = []
            }),
            mortgageId,
            scenarioId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("At least one disbursement must be selected for an alternative scenario.");
    }

    [Fact]
    public async Task UpdateScenario_WithValidRequest_UpdatesNameAndSchedule()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var disbursementIds = disbursements.Select(d => d.Id).ToList();

        var scenarioId = await client.CreateScenarioAsync(mortgageId, new CreateScenarioRequest
        {
            Name = "Original",
            DisbursementIds = disbursementIds,
            OverpaymentIds = []
        });

        var comparisonBefore = await client.GetScenarioComparisonAsync(mortgageId, scenarioId);
        var costDifferenceBefore = comparisonBefore.Rows.Last().CostDifference;
        costDifferenceBefore.Should().BeGreaterThan(0,
            because: "alt without overpayment should cost more than main which has the overpayment");

        await client.UpdateScenarioAsync(mortgageId, scenarioId, new UpdateScenarioRequest
        {
            Name = "Updated",
            DisbursementIds = disbursementIds,
            OverpaymentIds = [overpaymentId]
        });

        var scenarios = await client.GetScenariosAsync(mortgageId);
        var updated = scenarios.Should().ContainSingle(s => s.Id == scenarioId).Subject;
        updated.Name.Should().Be("Updated");
        updated.OverpaymentIds.Should().Contain(overpaymentId);

        var comparisonAfter = await client.GetScenarioComparisonAsync(mortgageId, scenarioId);
        comparisonAfter.AltScenarioName.Should().Be("Updated");
        var costDifferenceAfter = comparisonAfter.Rows.Last().CostDifference;
        costDifferenceAfter.Should().BeApproximately(0, 1,
            because: "alt with same overpayment as main should have negligible cost difference");
    }
}
