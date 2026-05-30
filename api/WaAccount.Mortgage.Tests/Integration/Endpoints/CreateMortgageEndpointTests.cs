using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Tests.TestData;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class CreateMortgageEndpointTests
{
    [Fact]
    public async Task CreateMortgage_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var functions = ownerContext.Mortgages.Functions;

        var result = await functions.CreateMortgage(HttpRequestFactory.CreateEmptyJson());

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task CreateMortgage_WithValidBody_PersistsMortgage()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var functions = ownerContext.Mortgages.Functions;

        var response = await functions.CreateMortgage(HttpRequestFactory.CreateJson(MortgageWorkflowTestData.CreateMortgageRequest));

        var created = response.Should().BeOfType<ObjectResult>().Subject;
        created.StatusCode.Should().Be(StatusCodes.Status201Created);
        var createdId = created.Value.Should().BeOfType<int>().Subject;

        createdId.Should().BeGreaterThan(0);
        var disbursements = await ownerContext.Disbursements.GetDisbursementsAsync(createdId);
        disbursements.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateMortgage_CreatedMortgageIsNotVisibleForAnotherUser()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var createdId = await ownerContext.Mortgages.CreateMortgageAsync(MortgageWorkflowTestData.CreateMortgageRequest);

        var otherUserContext = factory.CreateContext("another-user");
        var result = await otherUserContext.Disbursements.Functions.GetDisbursements(HttpRequestFactory.Create(), createdId);

        result.Should().BeOfType<NotFoundResult>();
    }
}

