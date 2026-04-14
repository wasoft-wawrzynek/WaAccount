using WaAccount.Degiro.Domain.Models;

namespace WaAccount.Degiro.Domain;

/// <summary>
/// Calculates how much of each prior-year loss can be deducted in each year, following PIT-38 rules:
/// losses are deductible within 5 years, at most 50% of the original loss per deduction year,
/// and only up to the net profit of the year in which the deduction is made.
/// Oldest losses are always prioritised to avoid expiration.
/// </summary>
public static class LossCarryforwardCalculator
{
    private const int MaxCarryforwardYears = 5;
    private const decimal MaxDeductionFraction = 0.5m;

    /// <summary>
    /// Calculates loss carryforward deductions for every year present in the input.
    /// </summary>
    /// <param name="netResultByYear">Net capital-gains result (revenue minus costs) per year.
    /// Negative values represent losses; positive values represent profits.</param>
    /// <returns>
    /// A dictionary keyed by year. Each value is the ordered list of prior-year losses visible
    /// from that year together with settlement amounts.
    /// </returns>
    public static IReadOnlyDictionary<int, IReadOnlyList<LossCarryforward>> Calculate(IReadOnlyDictionary<int, decimal> netResultByYear)
    {
        var deductions = ComputeDeductionMatrix(netResultByYear);
        return BuildResultPerYear(netResultByYear, deductions);
    }

    private static Dictionary<(int ProfitYear, int LossYear), decimal> ComputeDeductionMatrix(IReadOnlyDictionary<int, decimal> netResultByYear)
    {
        var deductions = new Dictionary<(int ProfitYear, int LossYear), decimal>();

        foreach (var profitYear in netResultByYear.Keys.OrderBy(y => y))
        {
            var netResult = netResultByYear[profitYear];
            if (netResult <= 0) continue;

            var availableProfit = netResult;

            // Oldest losses first (profitYear - MaxCarryforwardYears is oldest)
            for (int lossYear = profitYear - MaxCarryforwardYears; lossYear < profitYear; lossYear++)
            {
                if (!netResultByYear.TryGetValue(lossYear, out var lossResult) || lossResult >= 0)
                    continue;

                var originalLoss = Math.Abs(lossResult);
                var maxPerYear = originalLoss * MaxDeductionFraction;

                var alreadySettled = deductions
                    .Where(d => d.Key.LossYear == lossYear && d.Key.ProfitYear < profitYear)
                    .Sum(d => d.Value);

                var remaining = originalLoss - alreadySettled;
                if (remaining <= 0) continue;

                var deductibleNow = Math.Min(Math.Min(remaining, maxPerYear), availableProfit);
                if (deductibleNow <= 0) continue;

                deductions[(profitYear, lossYear)] = deductibleNow;
                availableProfit -= deductibleNow;

                if (availableProfit <= 0) break;
            }
        }

        return deductions;
    }

    private static IReadOnlyDictionary<int, IReadOnlyList<LossCarryforward>> BuildResultPerYear(
        IReadOnlyDictionary<int, decimal> netResultByYear,
        Dictionary<(int ProfitYear, int LossYear), decimal> deductions)
    {
        var result = new Dictionary<int, IReadOnlyList<LossCarryforward>>();

        foreach (var year in netResultByYear.Keys)
        {
            // Enumerable.Range(start, count): years from (year - MaxCarryforwardYears) to (year - 1)
            var entries = Enumerable.Range(year - MaxCarryforwardYears, MaxCarryforwardYears)
                .Where(lossYear => netResultByYear.TryGetValue(lossYear, out var r) && r < 0)
                .Select(lossYear =>
                {
                    var originalLoss = Math.Abs(netResultByYear[lossYear]);

                    var alreadySettled = deductions
                        .Where(d => d.Key.LossYear == lossYear && d.Key.ProfitYear < year)
                        .Sum(d => d.Value);

                    var settledThisYear = deductions.TryGetValue((year, lossYear), out var s) ? s : 0m;

                    return new LossCarryforward
                    {
                        LossYear = lossYear,
                        LossAmountPln = originalLoss,
                        AlreadySettledPln = alreadySettled,
                        SettledThisYearPln = settledThisYear
                    };
                })
                .ToList();

            result[year] = entries;
        }

        return result;
    }
}
