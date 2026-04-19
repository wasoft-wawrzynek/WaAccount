using FluentAssertions;
using WaAccount.Degiro.Domain;

namespace WaAccount.Degiro.Tests.Domain;

public class LossCarryforwardCalculatorTests
{
    [Fact]
    public void WhenNoPriorLosses_ReturnsEmptyListsForAllYears()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2021] = 500m,
            [2022] = 300m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        result[2021].Should().BeEmpty();
        result[2022].Should().BeEmpty();
    }

    [Fact]
    public void WhenCurrentYearHasNoProfit_SettlesNothing()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2021] = -1000m,
            [2022] = -200m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        result[2022].Should().ContainSingle();
        var entry = result[2022].Single();
        entry.LossYear.Should().Be(2021);
        entry.LossAmountPln.Should().Be(1000m);
        entry.AlreadySettledPln.Should().Be(0m);
        entry.SettledThisYearPln.Should().Be(0m);
    }

    [Fact]
    public void WhenProfitExceedsLoss_DeductsAtMostFiftyPercentOfLoss()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2021] = -1000m,
            [2022] = 2000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry = result[2022].Single(e => e.LossYear == 2021);
        entry.LossAmountPln.Should().Be(1000m);
        entry.AlreadySettledPln.Should().Be(0m);
        entry.SettledThisYearPln.Should().Be(500m);
    }

    [Fact]
    public void WhenProfitSmallerThanHalfLoss_DeductsUpToProfit()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2021] = -1000m,
            [2022] = 200m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry = result[2022].Single(e => e.LossYear == 2021);
        entry.SettledThisYearPln.Should().Be(200m);
    }

    [Fact]
    public void WhenLossOlderThanFiveYears_IsNotIncludedInDeduction()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2015] = -1000m,
            [2021] = 2000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        result[2021].Should().BeEmpty();
    }

    [Fact]
    public void WhenLossExactlyFiveYearsBack_IsDeductible()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2016] = -1000m,
            [2021] = 2000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry = result[2021].Single(e => e.LossYear == 2016);
        entry.SettledThisYearPln.Should().Be(500m);
    }

    [Fact]
    public void WhenTwoProfitYears_SecondYearSettlesRemainingLoss()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2021] = -1000m,
            [2022] = 2000m,
            [2023] = 2000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry2022 = result[2022].Single(e => e.LossYear == 2021);
        entry2022.AlreadySettledPln.Should().Be(0m);
        entry2022.SettledThisYearPln.Should().Be(500m);

        var entry2023 = result[2023].Single(e => e.LossYear == 2021);
        entry2023.AlreadySettledPln.Should().Be(500m);
        entry2023.SettledThisYearPln.Should().Be(500m);
    }

    [Fact]
    public void WhenLossFullySettledInPriorYears_ShowsZeroSettledThisYear()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2020] = -1000m,
            [2021] = 2000m,
            [2022] = 2000m,
            [2023] = 2000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry2023 = result[2023].Single(e => e.LossYear == 2020);
        entry2023.AlreadySettledPln.Should().Be(1000m);
        entry2023.SettledThisYearPln.Should().Be(0m);
    }

    [Fact]
    public void WhenMultipleLossYears_OldestLossIsSettledFirst()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2020] = -600m,
            [2021] = -400m,
            [2022] = 250m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry2020 = result[2022].Single(e => e.LossYear == 2020);
        var entry2021 = result[2022].Single(e => e.LossYear == 2021);

        entry2020.SettledThisYearPln.Should().Be(250m);
        entry2021.SettledThisYearPln.Should().Be(0m);
    }

    [Fact]
    public void WhenProfitCoversBothLosses_BothAreSettledUpToFiftyPercent()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2020] = -200m,
            [2021] = -400m,
            [2022] = 1000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var entry2020 = result[2022].Single(e => e.LossYear == 2020);
        var entry2021 = result[2022].Single(e => e.LossYear == 2021);

        entry2020.SettledThisYearPln.Should().Be(100m);
        entry2021.SettledThisYearPln.Should().Be(200m);
    }

    [Fact]
    public void TotalSettledThisYear_EqualsSumOfAllEntries()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2020] = -200m,
            [2021] = -400m,
            [2022] = 1000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        var totalSettled = result[2022].Sum(e => e.SettledThisYearPln);
        totalSettled.Should().Be(300m);
    }

    [Fact]
    public void WhenAllLossesOutsideFiveYearWindow_ReturnsEmptyList()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2010] = -500m,
            [2022] = 1000m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        result[2022].Should().BeEmpty();
    }

    [Fact]
    public void WhenOnlyLossYear_ContainsNoPriorLosses()
    {
        var netResults = new Dictionary<int, decimal>
        {
            [2022] = -800m,
        };

        var result = LossCarryforwardCalculator.Calculate(netResults);

        result[2022].Should().BeEmpty();
    }
}
