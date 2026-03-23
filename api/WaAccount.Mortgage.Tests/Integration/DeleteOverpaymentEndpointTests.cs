using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.Tests.Integration;

public class DeleteOverpaymentEndpointTests
{
    [Fact]
    public async Task DeleteOverpayment_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");

        var result = await functions.DeleteOverpayment(HttpRequestFactory.Create(), mortgageId, overpaymentId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task DeleteOverpayment_WhenMortgageBelongsToAnotherUser_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var result = await functions.DeleteOverpayment(HttpRequestFactory.Create(), mortgageId, overpaymentId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Mortgage {mortgageId} not found.");
    }

    [Fact]
    public async Task DeleteOverpayment_WhenOverpaymentDoesNotExist_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.DeleteOverpayment(HttpRequestFactory.Create(), mortgageId, 999_999);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be($"Overpayment 999999 not found for mortgage {mortgageId}.");
    }

    [Fact]
    public async Task DeleteOverpayment_WithValidRequest_RemovesOverpayment()
    {
        await using var context = TestContext.Create();

        var (mortgageId, overpaymentId) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var client = context.CreateClient("owner-user");

        await client.DeleteOverpaymentAsync(mortgageId, overpaymentId);

        var schedule = await client.GetMortgageScheduleAsync(mortgageId);
        schedule.Overpayments.Should().BeEmpty();
    }
}
