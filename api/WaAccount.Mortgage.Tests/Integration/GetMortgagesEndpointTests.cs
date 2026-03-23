using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetMortgagesEndpointTests
{
    [Fact]
    public async Task GetMortgages_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var result = await functions.GetMortgages(HttpRequestFactory.Create());

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetMortgages_WhenUserHasNoMortgages_ReturnsEmptyList()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("empty-user");

        var mortgages = await client.GetMortgagesAsync();

        mortgages.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMortgages_ReturnsOnlyCurrentUserMortgages()
    {
        await using var context = TestContext.Create();

        var ownerMortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        _ = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "other-user");

        var mortgages = await context.CreateClient("owner-user").GetMortgagesAsync();

        mortgages.Should().ContainSingle().Which.Id.Should().Be(ownerMortgageId);
    }
}
