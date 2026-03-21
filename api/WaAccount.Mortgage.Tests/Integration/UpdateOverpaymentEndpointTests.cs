using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class UpdateOverpaymentEndpointTests
{
    [Fact]
    public async Task UpdateOverpayment_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var request = HttpRequestFactory.CreateJson(new UpdateOverpaymentRequest
        {
            Amount = 2500m,
            PaymentDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.UpdateOverpayment(request, mortgageId, overpaymentId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task UpdateOverpayment_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var request = HttpRequestFactory.CreateJson(new UpdateOverpaymentRequest
        {
            Amount = 2500m,
            PaymentDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.UpdateOverpayment(request, mortgageId, overpaymentId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task UpdateOverpayment_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.UpdateOverpayment(HttpRequestFactory.CreateEmptyJson(), mortgageId, overpaymentId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task UpdateOverpayment_WhenAmountIsNotPositive_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var request = HttpRequestFactory.CreateJson(new UpdateOverpaymentRequest
        {
            Amount = 0m,
            PaymentDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.UpdateOverpayment(request, mortgageId, overpaymentId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Overpayment amount must be positive.");
    }

    [Fact]
    public async Task UpdateOverpayment_WithValidRequest_UpdatesOverpayment()
    {
        await using var context = TestContext.Create();

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var client = context.CreateClient("owner-user");

        var newDate = new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        await client.UpdateOverpaymentAsync(mortgageId, overpaymentId, newDate, 15000m);

        var schedule = await client.GetMortgageScheduleAsync(mortgageId);
        schedule.Overpayments.Should().ContainSingle();
        schedule.Overpayments[0].Id.Should().Be(overpaymentId);
        schedule.Overpayments[0].Amount.Should().Be(15000m);
        schedule.Overpayments[0].PaymentDate.Should().Be(newDate);
    }
}
