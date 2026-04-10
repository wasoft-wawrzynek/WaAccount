using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetMortgagesEndpointTests
{

    [Fact]
    public async Task GetMortgages_WhenUserHasNoMortgages_ReturnsEmptyList()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("empty-user");
        var client = ownerContext.Mortgages;

        var mortgages = await client.GetMortgagesAsync();

        mortgages.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMortgages_ReturnsOnlyCurrentUserMortgages()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var ownerMortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("other-user");
        _ = await MortgageEndpointTestHelper.CreateMortgageAsync(otherUserContext);

        var mortgages = await ownerContext.Mortgages.GetMortgagesAsync();

        mortgages.Should().ContainSingle().Which.Id.Should().Be(ownerMortgageId);
    }
}

