using FluentAssertions;
using WaAccount.Mortgage.Dto;
using WiborFrequency = WaAccount.Mortgage.Database.Models.WiborFrequency;

namespace WaAccount.Mortgage.Tests.Integration;

public class GetProjectedScheduleTests
{
    [Fact]
    public async Task GetProjectedSchedule_ReturnsBalanceMilestonesForFutureThresholds()
    {
        await using var context = TestContext.Create();
        var client = context.CreateClient("projection-user");

        var today = DateTime.UtcNow.Date;
        var disbursementDate = new DateTime(today.AddMonths(-2).Year, today.AddMonths(-2).Month, 5, 0, 0, 0, DateTimeKind.Utc);
        var firstRateDate = disbursementDate;

        var mortgageId = await client.CreateMortgageAsync(new CreateMortgageRequest
        {
            Name = "Projection milestones test",
            TotalInstallments = 120,
            GracePeriodMonths = 0,
            WiborFrequency = WiborFrequency.Wibor6M,
            BankMargin = 0.02m,
            InstallmentDay = 15,
            Disbursements =
            [
                new CreateMortgageDisbursement { Amount = 650000m }
            ]
        });

        var disbursementId = (await client.GetDisbursementsAsync(mortgageId)).Single().Id;
        await client.SetDisbursementDateAsync(mortgageId, disbursementId, disbursementDate);
        await client.SetInterestRatesAsync(mortgageId, firstRateDate, [0.06m]);

        var stats = await client.GetMortgageStatsAsync(mortgageId);
        var projectedSchedule = await client.GetProjectedScheduleAsync(mortgageId, 25000m);

        projectedSchedule.BalanceMilestones.Should().NotBeEmpty();

        var milestones = projectedSchedule.BalanceMilestones;
        milestones.Select(milestone => milestone.ThresholdAmount).Should().BeInDescendingOrder();
        milestones.Should().OnlyContain(milestone => milestone.ThresholdAmount > 0m);
        milestones.Should().OnlyContain(milestone => milestone.ThresholdAmount % 100000m == 0m);

        var expectedFirstThreshold = Math.Floor(stats.Costs.CurrentBalance / 100000m) * 100000m;
        milestones[0].ThresholdAmount.Should().Be(expectedFirstThreshold);
        milestones[0].ThresholdAmount.Should().Be(600000m);

        for (var i = 1; i < milestones.Count; i++)
        {
            (milestones[i - 1].ThresholdAmount - milestones[i].ThresholdAmount).Should().Be(100000m);
        }

        var balanceByDate = BuildBalanceByDate(
            stats.Costs.CurrentBalance,
            projectedSchedule.FutureInstallments,
            projectedSchedule.FutureOverpayments);

        milestones.Should().OnlyContain(milestone => balanceByDate.ContainsKey(milestone.CrossedOn.Date));

        foreach (var milestone in milestones)
        {
            var dayBalance = balanceByDate[milestone.CrossedOn.Date];
            dayBalance.BalanceBefore.Should().BeGreaterThanOrEqualTo(milestone.ThresholdAmount);
            dayBalance.BalanceAfter.Should().BeLessThan(milestone.ThresholdAmount);
        }
    }

    private static Dictionary<DateTime, BalanceChangeForDate> BuildBalanceByDate(
        decimal currentBalance,
        IEnumerable<Installment> futureInstallments,
        IEnumerable<Overpayment> futureOverpayments)
    {
        var principalByDate = futureInstallments
            .GroupBy(installment => installment.PaymentDate.Date)
            .ToDictionary(group => group.Key, group => group.Sum(installment => installment.PrincipalAmount));

        foreach (var group in futureOverpayments.GroupBy(overpayment => overpayment.PaymentDate.Date))
        {
            principalByDate.TryGetValue(group.Key, out var existing);
            principalByDate[group.Key] = existing + group.Sum(overpayment => overpayment.PrincipalReduction);
        }

        var orderedDates = principalByDate.Keys.OrderBy(date => date).ToList();
        var result = new Dictionary<DateTime, BalanceChangeForDate>();
        var remainingBalance = currentBalance;

        foreach (var date in orderedDates)
        {
            var balanceBefore = remainingBalance;
            var balanceAfter = Math.Max(0m, Math.Round(balanceBefore - principalByDate[date], 2, MidpointRounding.AwayFromZero));
            result[date] = new BalanceChangeForDate(balanceBefore, balanceAfter);
            remainingBalance = balanceAfter;
        }

        return result;
    }

    private sealed record BalanceChangeForDate(decimal BalanceBefore, decimal BalanceAfter);
}