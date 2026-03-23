using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class SetDisbursementDateEndpointTests
{
    [Fact]
    public async Task SetDisbursementDate_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var request = HttpRequestFactory.CreateJson(new SetDisbursementDateRequest
        {
            DisbursementDate = new DateTime(2024, 2, 10, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.SetDisbursementDate(request, mortgageId, disbursementId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task SetDisbursementDate_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var request = HttpRequestFactory.CreateJson(new SetDisbursementDateRequest
        {
            DisbursementDate = new DateTime(2024, 2, 10, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.SetDisbursementDate(request, mortgageId, disbursementId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task SetDisbursementDate_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.SetDisbursementDate(HttpRequestFactory.CreateEmptyJson(), mortgageId, disbursementId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task SetDisbursementDate_WhenDisbursementDoesNotExist_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var request = HttpRequestFactory.CreateJson(new SetDisbursementDateRequest
        {
            DisbursementDate = new DateTime(2024, 2, 10, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.SetDisbursementDate(request, mortgageId, 999_999);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Disbursement 999999 not found for mortgage {mortgageId}.");
    }

    [Fact]
    public async Task SetDisbursementDate_WithValidRequest_UpdatesSchedule()
    {
        await using var context = TestContext.Create();

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var client = context.CreateClient("owner-user");

        var newDate = new DateTime(2024, 3, 5, 0, 0, 0, DateTimeKind.Utc);
        await client.SetDisbursementDateAsync(mortgageId, disbursementId, newDate);

        var schedule = await client.GetMortgageScheduleAsync(mortgageId);
        schedule.Disbursements.Single(d => d.Id == disbursementId).DisbursementDate.Should().Be(newDate);
    }

    [Fact]
    public async Task SetDisbursementDate_WhenClearingDate_ClearsDisbursementDate()
    {
        await using var context = TestContext.Create();

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var client = context.CreateClient("owner-user");

        await client.SetDisbursementDateAsync(mortgageId, disbursementId, null);

        var schedule = await client.GetMortgageScheduleAsync(mortgageId);
        schedule.Disbursements.Single(d => d.Id == disbursementId).DisbursementDate.Should().BeNull();
    }
}
