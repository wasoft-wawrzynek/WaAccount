using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetDisbursementsEndpointTests
{
    [Fact]
    public async Task GetDisbursements_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");

        var result = await functions.GetDisbursements(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetDisbursements_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var result = await functions.GetDisbursements(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetDisbursements_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.GetDisbursements(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetDisbursements_WithValidRequest_ReturnsDisbursements()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var disbursements = await context.CreateClient("owner-user").GetDisbursementsAsync(mortgageId);

        disbursements.Should().HaveCount(2);
    }
}
