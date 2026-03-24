using FluentAssertions;
using Microsoft.AspNetCore.Http;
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
        var functions = context.CreateMortgageFunctions("owner-user");

        var response = await functions.CreateMortgage(HttpRequestFactory.CreateJson(MortgageWorkflowTestData.CreateMortgageRequest));

        var created = response.Should().BeOfType<ObjectResult>().Subject;
        created.StatusCode.Should().Be(StatusCodes.Status201Created);
        var createdId = created.Value.Should().BeOfType<int>().Subject;

        createdId.Should().BeGreaterThan(0);
        var client = context.CreateClient("owner-user");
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
