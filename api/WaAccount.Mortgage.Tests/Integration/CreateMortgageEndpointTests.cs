using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration;

public class CreateMortgageEndpointTests
{
    [Fact]
    public async Task CreateMortgage_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var request = HttpRequestFactory.CreateJson(MortgageWorkflowTestData.CreateMortgageRequest);

        var result = await functions.CreateMortgage(request);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task CreateMortgage_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.CreateMortgage(HttpRequestFactory.CreateEmptyJson());

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task CreateMortgage_WithValidBody_PersistsMortgage()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var createdId = await client.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        createdId.Should().BeGreaterThan(0);
        var disbursements = await client.GetDisbursementsAsync(createdId);
        disbursements.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateMortgage_CreatedMortgageIsNotVisibleForAnotherUser()
    {
        await using var context = TestContext.Create();

        var createdId = await context.CreateClient("owner-user").CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var result = await context.CreateMortgageFunctions("another-user").GetDisbursements(HttpRequestFactory.Create(), createdId);

        result.Should().BeOfType<NotFoundResult>();
    }
}
