using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Database;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Services;
using WaAccount.Degiro.Services.TransactionProcessors;

namespace WaAccount.Degiro.Tests.TestSupport;

internal sealed class ImportTestHarness : IAsyncDisposable
{
    private readonly InvestmentsDbContext _dbContext;

    internal ImportTestHarness()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase($"WaAccount.Degiro.Tests.Import-{Guid.NewGuid()}")
            .Options;

        _dbContext = new InvestmentsDbContext(options);

        var userRepository = new UserRepository(_dbContext);
        var transactionRepository = new TransactionRepository(_dbContext);
        var productRepository = new FinancialProductRepository(_dbContext);
        var lotRepository = new PurchaseLotRepository(_dbContext);
        var allocationRepository = new LotAllocationRepository(_dbContext);
        var positionRepository = new PositionRepository(_dbContext);
        var exchangeRateRepository = new ExchangeRateRepository(_dbContext);
        var exchangeRateService = new DeterministicExchangeRateService(exchangeRateRepository);

        var processors = new ITransactionProcessor[]
        {
            new BuyTransactionProcessor(productRepository, transactionRepository, lotRepository, positionRepository, exchangeRateService),
            new SaleTransactionProcessor(productRepository, transactionRepository, lotRepository, allocationRepository, positionRepository, exchangeRateService),
            new DividendTransactionProcessor(productRepository, transactionRepository, exchangeRateService),
            new FeeTransactionProcessor(productRepository, transactionRepository, exchangeRateService),
            new InterestTransactionProcessor(transactionRepository),
            new FxTransactionProcessor(transactionRepository),
            new TransferTransactionProcessor(transactionRepository),
            new FundConversionTransactionProcessor(productRepository, transactionRepository)
        };

        var processorFactory = new TransactionProcessorFactory(processors);
        Handler = new ImportFromCsvCommandHandler(userRepository, transactionRepository, processorFactory);
    }

    internal InvestmentsDbContext DbContext => _dbContext;

    internal ImportFromCsvCommandHandler Handler { get; }

    public ValueTask DisposeAsync()
    {
        return _dbContext.DisposeAsync();
    }

    private sealed class DeterministicExchangeRateService(IExchangeRateRepository exchangeRateRepository) : IExchangeRateService
    {
        private static readonly Dictionary<string, decimal> BaseRates = new(StringComparer.OrdinalIgnoreCase)
        {
            ["EUR"] = 4.30m,
            ["USD"] = 3.90m,
            ["GBP"] = 5.00m
        };

        public async Task<ExchangeRate?> GetTransactionExchangeRateAsync(string currency, DateTime transactionDate, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            {
                throw new ArgumentException($"Currency code \"{currency}\" is incorrect.", nameof(currency));
            }

            var code = currency.Trim().ToUpperInvariant();

            if (string.Equals(code, "PLN", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (string.Equals(code, "GBX", StringComparison.OrdinalIgnoreCase))
            {
                code = "GBP";
            }

            var rateDate = new DateTime(transactionDate.Year, transactionDate.Month, transactionDate.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(-1);
            var existing = await exchangeRateRepository.GetLastBeforeDateAsync(code, rateDate, cancellationToken);

            if (existing?.RateDate == rateDate)
            {
                return existing;
            }

            var publishDate = ResolvePublishDate(rateDate);

            await exchangeRateRepository.AddRangeAsync(
            [
                new ExchangeRate
                {
                    CurrencyCode = code,
                    RateDate = rateDate,
                    PublishDate = publishDate,
                    Rate = BaseRates.TryGetValue(code, out var baseRate) ? baseRate : 4m
                }
            ], cancellationToken);

            return await exchangeRateRepository.GetLastBeforeDateAsync(code, rateDate, cancellationToken);
        }

        private static DateTime ResolvePublishDate(DateTime rateDate)
        {
            return rateDate.DayOfWeek switch
            {
                DayOfWeek.Saturday => rateDate.AddDays(-1),
                DayOfWeek.Sunday => rateDate.AddDays(-2),
                _ => rateDate
            };
        }
    }
}
