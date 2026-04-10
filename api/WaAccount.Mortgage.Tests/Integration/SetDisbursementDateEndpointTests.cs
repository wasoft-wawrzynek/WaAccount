using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class SetDisbursementDateEndpointTests
{

    [Fact]
    public async Task SetDisbursementDate_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Disbursements.Functions;

        var request = HttpRequestFactory.CreateJson(new SetDisbursementDateRequest
        {
            DisbursementDate = new DateTime(2024, 2, 10, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.SetDisbursementDate(request, mortgageId, disbursementId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task SetDisbursementDate_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var functions = ownerContext.Disbursements.Functions;

        var result = await FunctionResultHelper.InvokeAsync(() => functions.SetDisbursementDate(HttpRequestFactory.CreateEmptyJson(), mortgageId, disbursementId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task SetDisbursementDate_WhenDisbursementDoesNotExist_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var functions = ownerContext.Disbursements.Functions;

        var request = HttpRequestFactory.CreateJson(new SetDisbursementDateRequest
        {
            DisbursementDate = new DateTime(2024, 2, 10, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.SetDisbursementDate(request, mortgageId, 999_999));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Disbursement 999999 not found for mortgage {mortgageId}.");
    }

    [Fact]
    public async Task SetDisbursementDate_WithValidRequest_UpdatesSchedule()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var client = ownerContext.Disbursements;

        var newDate = new DateTime(2024, 3, 5, 0, 0, 0, DateTimeKind.Utc);
        await client.SetDisbursementDateAsync(mortgageId, disbursementId, newDate);

        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        disbursements.Single(d => d.Id == disbursementId).DisbursementDate.Should().Be(newDate);
    }

    [Fact]
    public async Task SetDisbursementDate_WhenClearingDate_ClearsDisbursementDate()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, disbursementId) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var client = ownerContext.Disbursements;

        await client.SetDisbursementDateAsync(mortgageId, disbursementId, null);

        var disbursements = await client.GetDisbursementsAsync(mortgageId);
        disbursements.Single(d => d.Id == disbursementId).DisbursementDate.Should().BeNull();
    }
}

