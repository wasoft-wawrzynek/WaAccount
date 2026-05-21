using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class GetRateChangesEndpointTests
{
    [Fact]
    public async Task GetRateChanges_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Rates.Functions;

        var result = await functions.GetRateChanges(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetRateChanges_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var functions = ownerContext.Rates.Functions;

        var result = await functions.GetRateChanges(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetRateChanges_WithValidRequest_ReturnsRateChangesWithBankMargin()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var result = await ownerContext.Rates.GetRateChangesAsync(mortgageId);

        result.BankMargin.Should().BeGreaterThan(0);
        result.RateChanges.Should().HaveCount(1);
    }
}

