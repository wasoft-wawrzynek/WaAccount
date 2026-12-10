using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Common.Currency;
using WaAccount.Degiro.Database;
using WaAccount.Degiro.Database.Models;
using WaAccount.Degiro.Database.Repositories;
using WaAccount.Degiro.Services;
using WaAccount.Degiro.Tests.TestSupport;

namespace WaAccount.Degiro.Tests.Services;

public class ExchangeRateServiceTests
{
    [Fact]
    public async Task GetTransactionExchangeRateAsync_ReturnsNullForPln()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        var result = await service.GetTransactionExchangeRateAsync("PLN", TestDates.UtcDate(2026, 7, 15));

        result.Should().BeNull();
        nbpClient.Requests.Should().BeEmpty();
        repo.StoredRates.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTransactionExchangeRateAsync_ThrowsForInvalidCurrencyCode()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        Func<Task> action = () => service.GetTransactionExchangeRateAsync("EU", TestDates.UtcDate(2026, 7, 15));

        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetTransactionExchangeRateAsync_UsesExactPreviousDayFromDatabase_WithoutNbpCall()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        repo.Seed(new ExchangeRate
        {
            CurrencyCode = "EUR",
            RateDate = TestDates.UtcDate(2026, 7, 14),
            PublishDate = TestDates.UtcDate(2026, 7, 14),
            Rate = 4.22m
        });

        var result = await service.GetTransactionExchangeRateAsync("EUR", TestDates.UtcDate(2026, 7, 15));

        result.Should().NotBeNull();
        result!.RateDate.Should().Be(TestDates.UtcDate(2026, 7, 14));
        result.Rate.Should().Be(4.22m);
        nbpClient.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTransactionExchangeRateAsync_UsesGbpForGbx()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        repo.Seed(new ExchangeRate
        {
            CurrencyCode = "GBP",
            RateDate = TestDates.UtcDate(2026, 7, 14),
            PublishDate = TestDates.UtcDate(2026, 7, 14),
            Rate = 5.01m
        });

        var result = await service.GetTransactionExchangeRateAsync("GBX", TestDates.UtcDate(2026, 7, 15));

        result.Should().NotBeNull();
        result!.CurrencyCode.Should().Be("GBP");
        result.RateDate.Should().Be(TestDates.UtcDate(2026, 7, 14));
    }

    [Fact]
    public async Task GetTransactionExchangeRateAsync_WeekendRateDate_MapsToPreviousBusinessPublishDate()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        var weekendRateDate = TestDates.UtcDate(2026, 7, 19);
        var previousBusinessDay = TestDates.UtcDate(2026, 7, 17);

        nbpClient.SetResponse("USD", weekendRateDate, new NbpExchangeRateResult("USD", 3.95m, previousBusinessDay));

        var result = await service.GetTransactionExchangeRateAsync("USD", TestDates.UtcDate(2026, 7, 20));

        result.Should().NotBeNull();
        result!.RateDate.Should().Be(weekendRateDate);
        result.PublishDate.Should().Be(previousBusinessDay);
        result.Rate.Should().Be(3.95m);

        var usdRates = repo.StoredRates.Where(rate => rate.CurrencyCode == "USD").ToList();
        var expectedRateDate1 = TestDates.UtcDate(2026, 7, 19);
        var expectedRateDate2 = TestDates.UtcDate(2026, 7, 18);
        var expectedRateDate3 = TestDates.UtcDate(2026, 7, 17);

        usdRates.Should().HaveCount(3);
        usdRates.Should().Contain(rate => rate.RateDate == expectedRateDate1);
        usdRates.Should().Contain(rate => rate.RateDate == expectedRateDate2);
        usdRates.Should().Contain(rate => rate.RateDate == expectedRateDate3);
        usdRates.Should().OnlyContain(rate => rate.PublishDate == previousBusinessDay);
    }

    [Fact]
    public async Task GetTransactionExchangeRateAsync_FallsBackAcrossMissingDays()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        var targetRateDate = TestDates.UtcDate(2026, 7, 14);
        var publishDate = TestDates.UtcDate(2026, 7, 12);

        nbpClient.SetResponse("USD", targetRateDate, new NbpExchangeRateResult("USD", 3.88m, publishDate));

        var result = await service.GetTransactionExchangeRateAsync("USD", TestDates.UtcDate(2026, 7, 15));

        result.Should().NotBeNull();
        result!.RateDate.Should().Be(targetRateDate);
        result.PublishDate.Should().Be(publishDate);
        nbpClient.Requests.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetTransactionExchangeRateAsync_ThrowsWhenNoRateFoundInLookbackWindow()
    {
        var repo = new InMemoryExchangeRateRepository();
        var nbpClient = new StubNbpExchangeRateClient();
        var service = new ExchangeRateService(nbpClient, repo);

        Func<Task> action = () => service.GetTransactionExchangeRateAsync("USD", TestDates.UtcDate(2026, 7, 15));

        await action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ExchangeRateRepository_GetLastBeforeDateAsync_UsesRateDateNotPublishDate()
    {
        var options = new DbContextOptionsBuilder<DegiroDbContext>()
            .UseInMemoryDatabase($"ExchangeRateRepositoryTests-{Guid.NewGuid()}")
            .Options;

        await using var dbContext = new DegiroDbContext(options);
        dbContext.ExchangeRates.AddRange(
            new ExchangeRate
            {
                CurrencyCode = "USD",
                RateDate = TestDates.UtcDate(2026, 7, 14),
                PublishDate = TestDates.UtcDate(2026, 7, 10),
                Rate = 3.91m
            },
            new ExchangeRate
            {
                CurrencyCode = "USD",
                RateDate = TestDates.UtcDate(2026, 7, 13),
                PublishDate = TestDates.UtcDate(2026, 7, 14),
                Rate = 3.85m
            });

        await dbContext.SaveChangesAsync();

        var repository = new ExchangeRateRepository(dbContext);

        var result = await repository.GetLastBeforeDateAsync("usd", TestDates.UtcDate(2026, 7, 14));

        result.Should().NotBeNull();
        result!.RateDate.Should().Be(TestDates.UtcDate(2026, 7, 14));
        result.Rate.Should().Be(3.91m);
    }

    private sealed class InMemoryExchangeRateRepository : IExchangeRateRepository
    {
        private int _nextId = 1;

        public List<ExchangeRate> StoredRates { get; } = [];

        public Task<ExchangeRate?> GetLastBeforeDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
        {
            var code = currencyCode.Trim().ToUpperInvariant();
            var targetDate = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);

            var result = StoredRates
                .Where(rate => rate.CurrencyCode == code && rate.RateDate <= targetDate)
                .OrderByDescending(rate => rate.RateDate)
                .FirstOrDefault();

            return Task.FromResult(result);
        }

        public Task AddRangeAsync(List<ExchangeRate> rates, CancellationToken cancellationToken = default)
        {
            foreach (var rate in rates)
            {
                if (rate.Id == 0)
                {
                    rate.Id = _nextId++;
                }

                StoredRates.Add(rate);
            }

            return Task.CompletedTask;
        }

        public void Seed(params ExchangeRate[] rates)
        {
            foreach (var rate in rates)
            {
                if (rate.Id == 0)
                {
                    rate.Id = _nextId++;
                }

                StoredRates.Add(rate);
            }
        }
    }

    private sealed class StubNbpExchangeRateClient : INbpExchangeRateClient
    {
        private readonly Dictionary<(string CurrencyCode, DateTime Date), NbpExchangeRateResult?> _responses = new();

        public List<(string CurrencyCode, DateTime Date)> Requests { get; } = [];

        public Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
        {
            var code = currencyCode.Trim().ToUpperInvariant();
            var targetDate = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);

            Requests.Add((code, targetDate));

            _responses.TryGetValue((code, targetDate), out var result);
            return Task.FromResult(result);
        }

        public void SetResponse(string currencyCode, DateTime date, NbpExchangeRateResult? result)
        {
            var code = currencyCode.Trim().ToUpperInvariant();
            var targetDate = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);

            _responses[(code, targetDate)] = result;
        }
    }
}
