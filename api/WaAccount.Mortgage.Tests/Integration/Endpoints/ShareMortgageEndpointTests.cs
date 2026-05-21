using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class ShareMortgageEndpointTests
{
    [Fact]
    public async Task ShareMortgage_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var result = await FunctionResultHelper.InvokeAsync(() => ownerContext.Mortgages.Functions.ShareMortgage(HttpRequestFactory.CreateEmptyJson(), mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task ShareMortgage_WhenTargetUserIdIsEmpty_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var request = HttpRequestFactory.CreateJson(new ShareMortgageRequest
        {
            UserId = ""
        });

        var result = await FunctionResultHelper.InvokeAsync(() => ownerContext.Mortgages.Functions.ShareMortgage(request, mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Target user id is required.");
    }

    [Fact]
    public async Task ShareMortgage_WhenCurrentUserHasNoAccess_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var outsiderContext = factory.CreateContext("outsider-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var request = HttpRequestFactory.CreateJson(new ShareMortgageRequest
        {
            UserId = "target-user"
        });

        var result = await FunctionResultHelper.InvokeAsync(() => outsiderContext.Mortgages.Functions.ShareMortgage(request, mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task ShareMortgage_WithExistingUser_ReturnsNoContent()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var result = await FunctionResultHelper.InvokeAsync(() => ownerContext.Mortgages.Functions.ShareMortgage(
            HttpRequestFactory.CreateJson(new ShareMortgageRequest
            {
                UserId = "owner-user"
            }),
            mortgageId));

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task ShareMortgage_WhenRepeated_IsIdempotent()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);

        var request = HttpRequestFactory.CreateJson(new ShareMortgageRequest
        {
            UserId = "owner-user"
        });

        var firstResult = await FunctionResultHelper.InvokeAsync(() => ownerContext.Mortgages.Functions.ShareMortgage(request, mortgageId));
        firstResult.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);

        var secondResult = await FunctionResultHelper.InvokeAsync(() => ownerContext.Mortgages.Functions.ShareMortgage(
            HttpRequestFactory.CreateJson(new ShareMortgageRequest { UserId = "owner-user" }),
            mortgageId));

        secondResult.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);

        var ownerMortgages = await ownerContext.Mortgages.GetMortgagesAsync();
        ownerMortgages.Count(m => m.Id == mortgageId).Should().Be(1);
    }
}
