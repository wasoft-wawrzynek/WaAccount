using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class SetInterestRatesEndpointTests
{
    [Fact]
    public async Task SetInterestRates_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var request = HttpRequestFactory.CreateJson(new SetInterestRatesRequest
        {
            FirstRateDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Rates = [0.06m]
        });

        var result = await functions.SetInterestRates(request, mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task SetInterestRates_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var request = HttpRequestFactory.CreateJson(new SetInterestRatesRequest
        {
            FirstRateDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Rates = [0.06m]
        });

        var result = await functions.SetInterestRates(request, mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task SetInterestRates_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.SetInterestRates(HttpRequestFactory.CreateEmptyJson(), mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task SetInterestRates_WhenFirstRateDateIsMissingForInitialSetup_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var request = HttpRequestFactory.CreateJson(new SetInterestRatesRequest
        {
            FirstRateDate = null,
            Rates = [0.06m]
        });

        var result = await functions.SetInterestRates(request, mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("First rate date is required when no rates have been set yet.");
    }

    [Fact]
    public async Task SetInterestRates_WithValidRequest_StoresRateChanges()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var client = context.CreateClient("owner-user");

        await client.SetInterestRatesAsync(mortgageId, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), [0.055m, 0.0525m]);

        var rateChangesResult = await client.GetRateChangesAsync(mortgageId);
        rateChangesResult.RateChanges.Should().HaveCount(2);
        rateChangesResult.RateChanges[0].NewWiborRate.Should().Be(0.055m);
        rateChangesResult.RateChanges[0].EffectiveDate.Should().Be(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }
}
