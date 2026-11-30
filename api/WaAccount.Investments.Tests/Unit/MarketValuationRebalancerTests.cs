using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Unit;

public class MarketValuationRebalancerTests
{
    private const int Broker = 1;
    private const int Savings = 2;

    [Fact]
    public void Rebalance_WhenEarlierDepositIsCorrected_KeepsValuationValue()
    {
        // Deposit 1000, valuation to 1100 (stored +100); deposit corrected to 2000.
        var before = new[] { Deposit(1, Broker, 1000m, Day(1)), Valuation(2, Broker, 100m, Day(2)) };
        var after = new[] { Deposit(1, Broker, 2000m, Day(1)), before[1] };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 1);

        updates.Should().Equal(new ValuationDeltaUpdate(2, -900m));
    }

    [Fact]
    public void Rebalance_WhenEarlierOperationIsDeleted_KeepsValuationValue()
    {
        var before = new[] { Deposit(1, Broker, 1000m, Day(1)), Deposit(2, Broker, 500m, Day(2)), Valuation(3, Broker, 100m, Day(3)) };
        var after = new[] { before[0], before[2] };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 2);

        updates.Should().Equal(new ValuationDeltaUpdate(3, 600m));
    }

    [Fact]
    public void Rebalance_WithChainedValuations_OnlyTheFirstAfterTheChangeAbsorbsIt()
    {
        var before = new[]
        {
            Deposit(1, Broker, 1000m, Day(1)),
            Valuation(2, Broker, 100m, Day(2)),   // 1100
            Valuation(3, Broker, -50m, Day(3)),   // 1050
        };
        var after = new[] { Deposit(1, Broker, 1200m, Day(1)), before[1], before[2] };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 1);

        updates.Should().Equal(new ValuationDeltaUpdate(2, -100m));
    }

    [Fact]
    public void Rebalance_WhenValuationValueEqualsNewBalance_ProducesZeroDelta()
    {
        var before = new[] { Deposit(1, Broker, 1000m, Day(1)), Valuation(2, Broker, 100m, Day(2)) };
        var after = new[] { Deposit(1, Broker, 1100m, Day(1)), before[1] };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 1);

        updates.Should().Equal(new ValuationDeltaUpdate(2, 0m));
    }

    [Fact]
    public void Rebalance_WhenTheValuationItselfIsWritten_UsesItsNewDelta()
    {
        var before = new[] { Deposit(1, Broker, 1000m, Day(1)), Valuation(2, Broker, 100m, Day(2)) };
        var after = new[] { before[0], Valuation(2, Broker, 300m, Day(2)) };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 2);

        updates.Should().BeEmpty();
    }

    [Fact]
    public void Rebalance_WhenOperationOnAnotherAccountChanges_LeavesValuationAlone()
    {
        var before = new[] { Deposit(1, Broker, 1000m, Day(1)), Deposit(2, Savings, 300m, Day(1)), Valuation(3, Broker, 100m, Day(2)) };
        var after = new[] { before[0], Deposit(2, Savings, 900m, Day(1)), before[2] };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 2);

        updates.Should().BeEmpty();
    }

    [Fact]
    public void Rebalance_WhenOperationMovesAfterTheValuation_ValuationNoLongerSeesIt()
    {
        var before = new[] { Deposit(1, Broker, 1000m, Day(1)), Deposit(2, Broker, 200m, Day(2)), Valuation(3, Broker, 100m, Day(3)) };
        var after = new[] { before[0], Deposit(2, Broker, 200m, Day(4)), before[2] };

        var updates = MarketValuationRebalancer.Rebalance(before, after, writtenOperationId: 2);

        // Value 1300 must now be reached from 1000.
        updates.Should().Equal(new ValuationDeltaUpdate(3, 300m));
    }

    [Fact]
    public void Apply_ReplacesValuationDeltaWithoutModifyingInput()
    {
        var valuation = Valuation(2, Broker, 100m, Day(2));

        var result = MarketValuationRebalancer.Apply([valuation], [new ValuationDeltaUpdate(2, -900m)]);

        result.Single().InternalOperationEntries.Single().Amount.Should().Be(-900m);
        valuation.InternalOperationEntries.Single().Amount.Should().Be(100m);
    }

    private static DateTime Day(int day) => new(2026, 1, day, 0, 0, 0, DateTimeKind.Utc);

    private static Operation Deposit(int id, int accountId, decimal amount, DateTime date) => new()
    {
        Id = id,
        UserId = "u1",
        Type = OperationType.ExternalFlow,
        Date = date,
        InternalOperationEntries = [new InternalOperationEntry { AccountId = accountId, Amount = amount }],
        ExternalOperationEntries = [new ExternalOperationEntry { Amount = amount, CurrencyCode = "PLN" }],
    };

    private static Operation Valuation(int id, int accountId, decimal delta, DateTime date) => new()
    {
        Id = id,
        UserId = "u1",
        Type = OperationType.MarketValuationAdjustment,
        Date = date,
        InternalOperationEntries = [new InternalOperationEntry { AccountId = accountId, Amount = delta }],
        ExternalOperationEntries = [],
    };
}
