using FluentAssertions;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Queries;

namespace WaAccount.Degiro.Tests.Queries;

public class GetPitYearSummariesQueryTests
{
    [Fact]
    public async Task Handle_WhenPurchaseLotCurrencyIsPln_UsesPlnFallbackForPurchaseCost()
    {
        var allocation = new LotAllocation
        {
            CurrencyCode = "USD",
            SaleDate = new DateTime(2026, 5, 10),
            QuantitySold = 2m,
            SalePrice = 10m,
            SaleExchangeRate = new ExchangeRate { CurrencyCode = "USD", Rate = 4m, RateDate = new DateTime(2026, 5, 9), PublishDate = new DateTime(2026, 5, 9) },
            SaleTransaction = new Transaction
            {
                UserId = "user-1",
                Type = TransactionType.Sale,
                CurrencyCode = "USD",
                TransactionDate = new DateTime(2026, 5, 10),
                ExecutionDate = new DateTime(2026, 5, 10),
                Amount = 20m
            },
            PurchaseLot = new PurchaseLot
            {
                UserId = "user-1",
                CurrencyCode = "PLN",
                PurchaseDate = new DateTime(2026, 3, 1),
                PricePerUnit = 15m,
                QuantityPurchased = 2m,
                QuantityRemaining = 0m,
                Product = new FinancialProduct { Isin = "PL0000000001", Name = "Test" },
                Transaction = new Transaction
                {
                    UserId = "user-1",
                    Type = TransactionType.Purchase,
                    CurrencyCode = "PLN",
                    TransactionDate = new DateTime(2026, 3, 1),
                    ExecutionDate = new DateTime(2026, 3, 1),
                    Amount = -30m
                }
            }
        };

        var lotAllocationRepository = new StubLotAllocationRepository([allocation]);
        var transactionRepository = new StubTransactionRepository();
        var handler = new GetPitYearSummariesQueryHandler(lotAllocationRepository, transactionRepository);

        var result = await handler.Handle(new GetPitYearSummariesQuery("user-1"), CancellationToken.None);

        result.Should().ContainSingle();
        PitYearSummary summary = result.Single();
        summary.Year.Should().Be(2026);
        summary.CapitalGains.SalesRevenuePln.Should().Be(80m);
        summary.CapitalGains.SalesCostPln.Should().Be(30m);
        summary.CapitalGains.TaxDeductibleCostsPln.Should().Be(30m);
    }

    private sealed class StubLotAllocationRepository(IReadOnlyList<LotAllocation> allocations) : ILotAllocationRepository
    {
        public Task<LotAllocation> AddAsync(LotAllocation allocation, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<List<LotAllocation>> GetSalesAllocationsAsync(string userId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(allocations.ToList());
        }
    }

    private sealed class StubTransactionRepository : ITransactionRepository
    {
        public Task<Transaction> AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<HashSet<string>> GetExistingImportKeysAsync(string userId, IReadOnlyCollection<string> importKeys, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<List<Transaction>> GetDividendsAsync(string userId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<Transaction>());
        }

        public Task<List<Transaction>> GetFeesAsync(string userId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<Transaction>());
        }
    }
}
