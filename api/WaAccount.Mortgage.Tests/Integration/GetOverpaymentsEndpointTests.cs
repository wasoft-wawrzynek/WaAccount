using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetOverpaymentsEndpointTests
{

    [Fact]
    public async Task GetOverpayments_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateOverpaymentFunctions("another-user");

        var result = await functions.GetOverpayments(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetOverpayments_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateOverpaymentFunctions("owner-user");

        var result = await functions.GetOverpayments(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetOverpayments_WithValidRequest_ReturnsOverpayments()
    {
        await using var context = TestContext.Create();

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreateMortgageWithOverpaymentAsync(context, "owner-user");
        var overpayments = await context.CreateOverpaymentClient("owner-user").GetOverpaymentsAsync(mortgageId);

        overpayments.Should().HaveCount(1);
    }
}

