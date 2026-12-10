using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Tests.Integration.Endpoints;

public class GetOverpaymentStatsEndpointTests
{
    [Fact]
    public async Task GetOverpaymentStats_WhenMortgageBelongsToAnotherUser_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");

        var mortgageId = await MortgageEndpointTestHelper.CreateMortgageAsync(ownerContext);
        var otherUserContext = factory.CreateContext("another-user");
        var functions = otherUserContext.Overpayments.Functions;

        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), mortgageId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetOverpaymentStats_WhenMortgageDoesNotExist_ReturnsNotFound()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var functions = ownerContext.Overpayments.Functions;

        var result = await functions.GetOverpaymentStats(HttpRequestFactory.Create(), 999_999);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetOverpaymentStats_WithValidRequest_ReturnsCalculatedValues()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var overpaymentClient = ownerContext.Overpayments;
        var timelineClient = ownerContext.Timeline;
        var disbursementClient = ownerContext.Disbursements;

        var (mortgageId, _) = await MortgageEndpointTestHelper.CreatePreparedMortgageAsync(ownerContext);

        var today = DateTime.UtcNow.Date;
        var overpaymentInLastSixMonthsDate = today.AddMonths(-2);
        var overpaymentInLastYearDate = today.AddMonths(-8);
        var futureOverpaymentDate = today.AddMonths(1);

        await overpaymentClient.AddOverpaymentAsync(mortgageId, overpaymentInLastSixMonthsDate, 10000m);
        await overpaymentClient.AddOverpaymentAsync(mortgageId, overpaymentInLastYearDate, 12500m);
        await overpaymentClient.AddOverpaymentAsync(mortgageId, futureOverpaymentDate, 15000m);

        var stats = await overpaymentClient.GetOverpaymentStatsAsync(mortgageId);
        var overpayments = await overpaymentClient.GetOverpaymentsAsync(mortgageId);
        var timeline = await timelineClient.GetMortgageTimelineAsync(mortgageId);
        var disbursements = await disbursementClient.GetDisbursementsAsync(mortgageId);

        var expected = BuildExpectedStats(overpayments, timeline, disbursements, today);

        stats.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task GetOverpaymentStats_WhenMortgageHasNoDisbursementDateOrInstallments_ReturnsZeroAverages()
    {
        await using var factory = TestContextFactory.Create();
        var ownerContext = factory.CreateContext("owner-user");
        var mortgageClient = ownerContext.Mortgages;
        var overpaymentClient = ownerContext.Overpayments;

        var mortgageId = await mortgageClient.CreateMortgageAsync(new CreateMortgageRequest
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

        var stats = await overpaymentClient.GetOverpaymentStatsAsync(mortgageId);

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

