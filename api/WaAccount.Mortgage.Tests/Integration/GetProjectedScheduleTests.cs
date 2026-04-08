using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;
using WiborFrequency = WaAccount.Mortgage.Database.Models.WiborFrequency;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetProjectedScheduleTests
{
    [Fact]
    public async Task GetProjectedSchedule_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");

        var result = await functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(new ProjectedScheduleRequest(25000m)), mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetProjectedSchedule_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var result = await functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(new ProjectedScheduleRequest(25000m)), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetProjectedSchedule_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(new ProjectedScheduleRequest(25000m)), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetProjectedSchedule_WhenMonthlyPaymentIsNotPositive_ReturnsBadRequest()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");

        var result = await functions.GetProjectedSchedule(HttpRequestFactory.CreateJson(new ProjectedScheduleRequest(0m)), mortgageId);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Monthly payment must be greater than 0.");
    }

    [Fact]
    public async Task GetProjectedSchedule_WithSimpleFutureData_ReturnsHardcodedExpectedValues()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("projection-user");

        var disbursementDate = new DateTime(2099, 1, 20, 0, 0, 0, DateTimeKind.Utc);
        var firstRateDate = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var mortgageId = await client.CreateMortgageAsync(new CreateMortgageRequest
        {
            Name = "Projection hardcoded values test",
            TotalInstallments = 4,
            GracePeriodMonths = 0,
            WiborFrequency = WiborFrequency.Wibor6M,
            BankMargin = 0m,
            InstallmentDay = 15,
            Disbursements =
            [
                new CreateMortgageDisbursement { Amount = 120000m }
            ]
        });

        var disbursementId = (await client.GetDisbursementsAsync(mortgageId)).Single().Id;
        await client.SetDisbursementDateAsync(mortgageId, disbursementId, disbursementDate);
        await client.SetInterestRatesAsync(mortgageId, firstRateDate, [0m]);

        var projectedSchedule = await client.GetProjectedScheduleAsync(mortgageId, 30000m);

        projectedSchedule.EstimatedPayoffDate.Should().Be(new DateTime(2099, 5, 15, 0, 0, 0, DateTimeKind.Utc));
        projectedSchedule.TotalFutureInstallmentCost.Should().Be(120000m);
        projectedSchedule.TotalFutureOverpaymentCost.Should().Be(0m);
        projectedSchedule.TotalFutureInterest.Should().Be(0m);

        projectedSchedule.FutureOverpayments.Should().BeEmpty();
        projectedSchedule.BalanceMilestones.Should().BeEmpty();

        projectedSchedule.FutureInstallments.Should().HaveCount(4);
        projectedSchedule.FutureInstallments.Select(i => i.InstallmentNumber).Should().Equal([1, 2, 3, 4]);
        projectedSchedule.FutureInstallments.Select(i => i.PaymentDate).Should().Equal(
            new DateTime(2099, 2, 15, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2099, 3, 15, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2099, 4, 15, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2099, 5, 15, 0, 0, 0, DateTimeKind.Utc));

        projectedSchedule.FutureInstallments.Select(i => i.BalanceBefore).Should().Equal([120000m, 90000m, 60000m, 30000m]);
        projectedSchedule.FutureInstallments.Select(i => i.InstallmentAmount).Should().Equal([30000m, 30000m, 30000m, 30000m]);
        projectedSchedule.FutureInstallments.Select(i => i.InterestAmount).Should().Equal([0m, 0m, 0m, 0m]);
        projectedSchedule.FutureInstallments.Select(i => i.PrincipalAmount).Should().Equal([30000m, 30000m, 30000m, 30000m]);
    }
}