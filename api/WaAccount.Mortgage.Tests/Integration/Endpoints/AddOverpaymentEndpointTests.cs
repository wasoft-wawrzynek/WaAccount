using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class AddOverpaymentEndpointTests
{
    [Fact]
    public async Task AddOverpayment_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Overpayments.Functions;

        var request = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 2000m,
            PaymentDate = new DateTime(2024, 2, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.AddOverpayment(request, mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task AddOverpayment_WhenRequestBodyIsMissing_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var functions = ownerContext.Overpayments.Functions;

        var result = await FunctionResultHelper.InvokeAsync(() => functions.AddOverpayment(HttpRequestFactory.CreateEmptyJson(), mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Invalid request body.");
    }

    [Fact]
    public async Task AddOverpayment_WhenAmountIsNotPositive_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var functions = ownerContext.Overpayments.Functions;

        var request = HttpRequestFactory.CreateJson(new AddOverpaymentRequest
        {
            Amount = 0m,
            PaymentDate = new DateTime(2024, 2, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var result = await FunctionResultHelper.InvokeAsync(() => functions.AddOverpayment(request, mortgageId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Overpayment amount must be positive.");
    }

    [Fact]
    public async Task AddOverpayment_WithValidRequest_AddsOverpayment()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var client = ownerContext.Overpayments;

        var paymentDate = new DateTime(2024, 6, 10, 0, 0, 0, DateTimeKind.Utc);
        await client.AddOverpaymentAsync(mortgageId, paymentDate, 12000m);

        var overpayments = await client.GetOverpaymentsAsync(mortgageId);
        overpayments.Should().ContainSingle();
        overpayments[0].Amount.Should().Be(12000m);
        overpayments[0].PaymentDate.Should().Be(paymentDate);
    }

    [Fact]
    public async Task AddOverpayment_WhenAnotherOverpaymentExistsOnSameDay_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);
        var functions = ownerContext.Overpayments.Functions;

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

        var firstResult = await FunctionResultHelper.InvokeAsync(() => functions.AddOverpayment(firstRequest, mortgageId));
        firstResult.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(204);

        var secondResult = await FunctionResultHelper.InvokeAsync(() => functions.AddOverpayment(secondRequest, mortgageId));

        var badRequest = secondResult.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"An overpayment for {paymentDate:yyyy-MM-dd} already exists for mortgage {mortgageId}.");
    }
}

