using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration;

public class ScenarioEndpointTests
{
    [Fact]
    public async Task GetScenarios_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");

        var result = await functions.GetScenarios(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetScenarios_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var result = await functions.GetScenarios(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task CreateScenario_WithValidData_ReturnsCreatedWithId()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var trancheId = disbursements[0].Id;

        var request = new CreateScenarioRequest
        {
            Name = "No overpayments scenario",
            TrancheIds = [trancheId],
            OverpaymentIds = []
        };

        var result = await context.MortgageFunctions.CreateScenario(HttpRequestFactory.CreateJson(request), mortgageId);

        result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(201);
    }

    [Fact]
    public async Task CreateScenario_WithNoTranches_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var request = new CreateScenarioRequest
        {
            Name = "Invalid scenario",
            TrancheIds = [],
            OverpaymentIds = []
        };

        var result = await context.MortgageFunctions.CreateScenario(HttpRequestFactory.CreateJson(request), mortgageId);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateAndGetScenarios_ReturnsDefinedScenarios()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var trancheId = disbursements[0].Id;

        await client.CreateScenarioAsync(mortgageId, "Scenario A", [trancheId], []);
        await client.CreateScenarioAsync(mortgageId, "Scenario B", [trancheId], []);

        var scenarios = await client.GetScenariosAsync(mortgageId);

        scenarios.Should().HaveCount(2);
        scenarios[0].Name.Should().Be("Scenario A");
        scenarios[1].Name.Should().Be("Scenario B");
    }

    [Fact]
    public async Task UpdateScenario_WithValidData_UpdatesScenario()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var trancheId = disbursements[0].Id;

        var scenarioId = await client.CreateScenarioAsync(mortgageId, "Original Name", [trancheId], []);

        await client.UpdateScenarioAsync(mortgageId, scenarioId, "Updated Name", [trancheId], []);

        var scenarios = await client.GetScenariosAsync(mortgageId);
        scenarios.Should().HaveCount(1);
        scenarios[0].Name.Should().Be("Updated Name");
    }

    [Fact]
    public async Task DeleteScenario_RemovesScenario()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var trancheId = disbursements[0].Id;

        var scenarioId = await client.CreateScenarioAsync(mortgageId, "To Delete", [trancheId], []);

        await client.DeleteScenarioAsync(mortgageId, scenarioId);

        var scenarios = await client.GetScenariosAsync(mortgageId);
        scenarios.Should().BeEmpty();
    }

    [Fact]
    public async Task GetComparisonTimeline_WithValidScenario_ReturnsComparison()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("integration-user");

        var mortgageId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        var trancheIdsByAmount = disbursements.ToDictionary(t => t.Amount, t => t.Id);

        foreach (var tranche in MortgageWorkflowTestData.Disbursements)
        {
            await client.SetDisbursementDateAsync(mortgageId, trancheIdsByAmount[tranche.Amount], tranche.Date);
        }

        await client.SetInterestRatesAsync(mortgageId, MortgageWorkflowTestData.InitialRateDate, MortgageWorkflowTestData.InterestRateChanges);

        foreach (var overpayment in MortgageWorkflowTestData.Overpayments)
        {
            await client.AddOverpaymentAsync(mortgageId, overpayment.Date, overpayment.Amount);
        }

        var updatedDisbursements = await client.GetDisbursementsAsync(mortgageId);
        var scenarioTrancheIds = updatedDisbursements.Select(d => d.Id).ToList();

        var scenarioId = await client.CreateScenarioAsync(mortgageId, "No overpayments", scenarioTrancheIds, []);

        var comparison = await client.GetComparisonTimelineAsync(mortgageId, scenarioId);

        comparison.Should().NotBeNull();
        comparison.ScenarioId.Should().Be(scenarioId);
        comparison.ScenarioName.Should().Be("No overpayments");

        var installmentEvents = comparison.Events
            .OfType<ComparisonInstallmentEvent>()
            .ToList();

        installmentEvents.Should().NotBeEmpty();

        var lastInstallment = installmentEvents.Last();
        lastInstallment.ScenarioTotalCost.Should().BeGreaterThan(lastInstallment.MainTotalCost,
            "scenario without overpayments should be more expensive overall");
        lastInstallment.CostDifference.Should().BePositive(
            "positive difference means scenario costs more");
    }
}
