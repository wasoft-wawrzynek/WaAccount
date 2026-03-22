using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class AddOverpaymentEndpointTests
{
    [Fact]
    public async Task AddOverpayment_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var request = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 2000m,
            PaymentDate = new DateTime(2024, 2, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.AddOverpayment(request, mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task AddOverpayment_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var request = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 2000m,
            PaymentDate = new DateTime(2024, 2, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.AddOverpayment(request, mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task AddOverpayment_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.AddOverpayment(HttpRequestFactory.CreateEmptyJson(), mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task AddOverpayment_WhenAmountIsNotPositive_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var request = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 0m,
            PaymentDate = new DateTime(2024, 2, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await functions.AddOverpayment(request, mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Overpayment amount must be positive.");
    }

    [Fact]
    public async Task AddOverpayment_WithValidRequest_AddsOverpayment()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var client = context.CreateClient("owner-user");

        var paymentDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        await client.AddOverpaymentAsync(mortgageId, paymentDate, 12000m);

        var schedule = await client.GetMortgageScheduleAsync(mortgageId);
        schedule.Overpayments.Should().ContainSingle();
        schedule.Overpayments[0].Amount.Should().Be(12000m);
        schedule.Overpayments[0].PaymentDate.Should().Be(paymentDate);
        schedule.Overpayments[0].AccruedInterest.Should().BeGreaterThan(0m);
        schedule.Overpayments[0].PrincipalReduction.Should().BeGreaterThan(0m);
        (schedule.Overpayments[0].AccruedInterest + schedule.Overpayments[0].PrincipalReduction)
            .Should()
            .BeApproximately(12000m, 0.01m);
    }

    [Fact]
    public async Task AddOverpayment_WhenAnotherOverpaymentExistsOnSameDay_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var paymentDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        var firstRequest = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 12000m,
            PaymentDate = paymentDate
        });
        var secondRequest = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 5000m,
            PaymentDate = paymentDate
        });

        var firstResult = await functions.AddOverpayment(firstRequest, mortgageId);
        firstResult.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(204);

        var secondResult = await functions.AddOverpayment(secondRequest, mortgageId);

        var badRequest = secondResult.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"An overpayment for {paymentDate:yyyy-MM-dd} already exists for mortgage {mortgageId}.");
    }
}
