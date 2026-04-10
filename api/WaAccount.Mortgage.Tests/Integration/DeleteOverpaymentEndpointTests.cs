using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.Tests.Integration;

public class DeleteOverpaymentEndpointTests
{

    [Fact]
    public async Task DeleteOverpayment_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Overpayments.Functions;

        var result = await FunctionResultHelper.InvokeAsync(() => functions.DeleteOverpayment(HttpRequestFactory.Create(), mortgageId, overpaymentId));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task DeleteOverpayment_WhenOverpaymentDoesNotExist_ReturnsBadRequest()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var functions = ownerContext.Overpayments.Functions;

        var result = await FunctionResultHelper.InvokeAsync(() => functions.DeleteOverpayment(HttpRequestFactory.Create(), mortgageId, 999_999));

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Overpayment 999999 not found for mortgage {mortgageId}.");
    }

    [Fact]
    public async Task DeleteOverpayment_WithValidRequest_RemovesOverpayment()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(ownerContext);
        var client = ownerContext.Overpayments;

        await client.DeleteOverpaymentAsync(mortgageId, overpaymentId);

        var overpayments = await client.GetOverpaymentsAsync(mortgageId);
        overpayments.Should().BeEmpty();
    }
}

