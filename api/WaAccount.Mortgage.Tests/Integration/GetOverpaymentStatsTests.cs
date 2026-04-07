using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetOverpaymentStatsTests
{
    [Fact]
    public async Task GetOverpaymentStats_WhenUserIsUnauthorized_ReturnsUnauthorized()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions(null);

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");

        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetOverpaymentStats_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var context = TestContext.Create();

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(context, "owner-user");
        var functions = context.CreateMortgageFunctions("another-user");

        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetOverpaymentStats_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var context = TestContext.Create();
        var functions = context.CreateMortgageFunctions("owner-user");

        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetOverpaymentStats_WithValidRequest_ReturnsCalculatedValues()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(context, "owner-user");

        var today = DateTime.UtcNow.Date;
        var overpaymentInLastSixMonthsDate = today.AddMonths(-2);
        var overpaymentInLastYearDate = today.AddMonths(-8);
        var futureOverpaymentDate = today.AddMonths(1);

        await client.AddOverpaymentAsync(mortgageId, overpaymentInLastSixMonthsDate, 1000m);
        await client.AddOverpaymentAsync(mortgageId, overpaymentInLastYearDate, 2500m);
        await client.AddOverpaymentAsync(mortgageId, futureOverpaymentDate, 9999m);

        var stats = await client.GetOverpaymentStatsAsync(mortgageId);
        var overpayments = await client.GetOverpaymentsAsync(mortgageId);
        var timeline = await client.GetMortgageTimelineAsync(mortgageId);
        var disbursements = await client.GetDisbursementsAsync(mortgageId);

        var expected = BuildExpectedStats(overpayments, timeline, disbursements, today);

        stats.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task GetOverpaymentStats_WhenMortgageHasNoDisbursementDateOrInstallments_ReturnsZeroAverages()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("owner-user");

        var mortgageId = await client.CreateMortgageAsync(new CreateMortgageRequest
        {
            Name = "No disbursement overpayment stats test",
            TotalInstallments = 120,
            GracePeriodMonths = 0,
            WiborFrequency = WaAccount.Mortgage.Database.Models.WiborFrequency.Wibor6M,
            BankMargin = 0.02m,
            InstallmentDay = 15,
            Disbursements =
            [
                new CreateMortgageDisbursement { Amount = 500000m }
            ]
        });

        var stats = await client.GetOverpaymentStatsAsync(mortgageId);

        stats.LastSixMonths.AvgOverpayment.Should().Be(0m);
        stats.LastSixMonths.AvgTotal.Should().Be(0m);

        stats.LastYear.AvgOverpayment.Should().Be(0m);
        stats.LastYear.AvgTotal.Should().Be(0m);

        stats.AllTime.AvgOverpayment.Should().Be(0m);
        stats.AllTime.AvgTotal.Should().Be(0m);
    }

    private static OverpaymentStats BuildExpectedStats(IReadOnlyCollection<Overpayment> overpayments, MortgageTimeline timeline, IReadOnlyCollection<Disbursement> disbursements, DateTime today)
    {
        var installmentEvents = timeline.Events
            .OfType<InstallmentTimelineEvent>()
            .Select(e => new Installment(e.Date, e.InstallmentAmount))
            .ToList();

        var firstDisbursementDate = disbursements
            .Where(d => d.DisbursementDate.HasValue)
            .Select(d => d.DisbursementDate!.Value.Date)
            .OrderBy(d => d)
            .FirstOrDefault(today);

        return new OverpaymentStats(
            LastSixMonths: BuildPeriodStats(overpayments, installmentEvents, today.AddMonths(-6), today),
            LastYear: BuildPeriodStats(overpayments, installmentEvents, today.AddMonths(-12), today),
            AllTime: BuildPeriodStats(overpayments, installmentEvents, firstDisbursementDate, today));
    }

    private static OverpaymentPeriodStats BuildPeriodStats(IEnumerable<Overpayment> allOverpayments, IEnumerable<Installment> allInstallments, DateTime periodStart, DateTime periodEnd)
    {
        var months = Math.Max(1, CountMonths(periodStart, periodEnd));

        var overpaymentSum = allOverpayments
            .Where(o => o.PaymentDate.Date >= periodStart && o.PaymentDate.Date <= periodEnd)
            .Sum(o => o.Amount);

        var installmentSum = allInstallments
            .Where(i => i.PaymentDate.Date >= periodStart && i.PaymentDate.Date <= periodEnd)
            .Sum(i => i.InstallmentAmount);

        return new OverpaymentPeriodStats(
            AvgOverpayment: Math.Round(overpaymentSum / months, 2),
            AvgTotal: Math.Round((overpaymentSum + installmentSum) / months, 2));
    }

    private static int CountMonths(DateTime from, DateTime to) => (to.Year - from.Year) * 12 + (to.Month - from.Month);

    private sealed record Installment(DateTime PaymentDate, decimal InstallmentAmount);
}
