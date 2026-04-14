using MediatR;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Domain;
using WaAccount.Degiro.Dto;

namespace WaAccount.Degiro.Queries;

public record GetPitYearSummariesQuery(string UserId) : IRequest<IReadOnlyList<PitYearSummary>>;

public class GetPitYearSummariesQueryHandler(ILotAllocationRepository lotAllocationRepository, ITransactionRepository transactionRepository)
    : IRequestHandler<GetPitYearSummariesQuery, IReadOnlyList<PitYearSummary>>
{
    private const decimal DividendTaxRate = 0.19m;

    public async Task<IReadOnlyList<PitYearSummary>> Handle(GetPitYearSummariesQuery request, CancellationToken cancellationToken)
    {
        var allocations = await lotAllocationRepository.GetSalesAllocationsAsync(request.UserId, cancellationToken);
        var fees = await transactionRepository.GetFeesAsync(request.UserId, cancellationToken);
        var dividends = await transactionRepository.GetDividendsAsync(request.UserId, cancellationToken);

        var yearlyValues = new Dictionary<int, YearAggregation>();

        foreach (var allocation in allocations)
        {
            var year = allocation.SaleDate.Year;
            var aggregation = GetOrCreate(yearlyValues, year);

            var saleRate = ResolveRate(allocation.CurrencyCode, allocation.SaleExchangeRate?.Rate ?? allocation.SaleTransaction.ExchangeRate?.Rate);
            var purchaseRate = ResolveRate(allocation.PurchaseLot.CurrencyCode, allocation.PurchaseExchangeRate?.Rate ?? allocation.PurchaseLot.ExchangeRate?.Rate);

            var saleValuePln = allocation.SalePrice * saleRate * allocation.QuantitySold;
            var soldUnitsCostPln = allocation.PurchaseLot.PricePerUnit * purchaseRate * allocation.QuantitySold;

            aggregation.SalesRevenuePln += saleValuePln;
            aggregation.SoldUnitsCostPln += soldUnitsCostPln;
        }

        foreach (var fee in fees)
        {
            var year = fee.TransactionDate.Year;
            var aggregation = GetOrCreate(yearlyValues, year);

            var feeAmountPln = ConvertAmountToPln(fee.Amount, fee.CurrencyCode, fee.ExchangeRate?.Rate);
            aggregation.FeesPln += Math.Abs(feeAmountPln);
        }

        foreach (var dividend in dividends)
        {
            var year = dividend.TransactionDate.Year;
            var aggregation = GetOrCreate(yearlyValues, year);

            aggregation.DividendsPln += ConvertAmountToPln(dividend.Amount, dividend.CurrencyCode, dividend.ExchangeRate?.Rate);
        }

        var lossLookup = yearlyValues.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.SalesRevenuePln - (entry.Value.SoldUnitsCostPln + entry.Value.FeesPln));

        var carryforwards = LossCarryforwardCalculator.Calculate(lossLookup);

        return yearlyValues
            .OrderByDescending(entry => entry.Key)
            .Select(entry =>
            {
                var settlementEntries = carryforwards.TryGetValue(entry.Key, out var cf) ? cf : [];
                var previousYearLosses = settlementEntries
                    .Select(s => new PreviousYearLoss
                    {
                        Year = s.LossYear,
                        LossAmountPln = Decimal.Round(s.LossAmountPln, 2, MidpointRounding.AwayFromZero),
                        AlreadySettledPln = Decimal.Round(s.AlreadySettledPln, 2, MidpointRounding.AwayFromZero),
                        SettledThisYearPln = Decimal.Round(s.SettledThisYearPln, 2, MidpointRounding.AwayFromZero)
                    })
                    .ToList();

                return new PitYearSummary
                {
                    Year = entry.Key,
                    CapitalGains = new PitCapitalGainsSummary
                    {
                        SalesRevenuePln = Decimal.Round(entry.Value.SalesRevenuePln, 2, MidpointRounding.AwayFromZero),
                        SalesCostPln = Decimal.Round(entry.Value.SoldUnitsCostPln, 2, MidpointRounding.AwayFromZero),
                        TransactionFeesPln = Decimal.Round(entry.Value.FeesPln, 2, MidpointRounding.AwayFromZero),
                        TaxDeductibleCostsPln = Decimal.Round(entry.Value.SoldUnitsCostPln + entry.Value.FeesPln, 2, MidpointRounding.AwayFromZero),
                        PreviousYearLosses = previousYearLosses,
                        TotalLossToDeductPln = previousYearLosses.Sum(l => l.SettledThisYearPln)
                    },
                    Dividends = new PitDividendsSummary
                    {
                        DividendsTotalPln = Decimal.Round(entry.Value.DividendsPln, 2, MidpointRounding.AwayFromZero),
                        DividendTaxPln = Decimal.Round(entry.Value.DividendsPln * DividendTaxRate, 2, MidpointRounding.AwayFromZero)
                    }
                };
            })
            .ToList();
    }

    private static decimal ConvertAmountToPln(decimal amount, string currencyCode, decimal? rate)
    {
        if (string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            return amount;
        }

        return rate.HasValue ? amount * rate.Value : 0m;
    }

    private static decimal ResolveRate(string currencyCode, decimal? rate)
    {
        if (string.Equals(currencyCode, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            return 1m;
        }

        return rate ?? 0m;
    }

    private static YearAggregation GetOrCreate(Dictionary<int, YearAggregation> yearlyValues, int year)
    {
        if (!yearlyValues.TryGetValue(year, out var aggregation))
        {
            aggregation = new YearAggregation();
            yearlyValues[year] = aggregation;
        }

        return aggregation;
    }

    private sealed class YearAggregation
    {
        public decimal SalesRevenuePln { get; set; }
        public decimal SoldUnitsCostPln { get; set; }
        public decimal FeesPln { get; set; }
        public decimal DividendsPln { get; set; }
    }
}
