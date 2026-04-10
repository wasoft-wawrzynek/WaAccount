using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class UpdateOverpaymentEndpointTests
{

    [Fact]
    public async Task UpdateOverpayment_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Overpayments.Functions;

        var request = HttpRequestFactory.CreateJson(new UpdateOverpaymentRequest
        {
            Amount = 2500m,
            PaymentDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.UpdateOverpayment(request, mortgageId, overpaymentId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task UpdateOverpayment_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var functions = ownerContext.Overpayments.Functions;

        var result = await FunctionResultHelper.InvokeAsync(() => functions.UpdateOverpayment(HttpRequestFactory.CreateEmptyJson(), mortgageId, overpaymentId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task UpdateOverpayment_WhenAmountIsNotPositive_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var functions = ownerContext.Overpayments.Functions;

        var request = HttpRequestFactory.CreateJson(new UpdateOverpaymentRequest
        {
            Amount = 0m,
            PaymentDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.UpdateOverpayment(request, mortgageId, overpaymentId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Overpayment amount must be positive.");
    }

    [Fact]
    public async Task UpdateOverpayment_WithValidRequest_UpdatesOverpayment()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var client = ownerContext.Overpayments;

        var newDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        await client.UpdateOverpaymentAsync(mortgageId, overpaymentId, newDate, 15000m);

        var overpayments = await client.GetOverpaymentsAsync(mortgageId);
        overpayments.Should().ContainSingle();
        overpayments[0].Id.Should().Be(overpaymentId);
        overpayments[0].Amount.Should().Be(15000m);
        overpayments[0].PaymentDate.Should().Be(newDate);
    }
}

