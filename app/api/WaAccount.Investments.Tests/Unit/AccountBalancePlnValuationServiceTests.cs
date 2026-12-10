using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Common.Currency;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Unit;

public class AccountBalancePlnValuationServiceTests
{
    [Fact]
    public async Task GetApproximatePlnBalancesAsync_WhenForeignCurrencyAccountExists_ReturnsApproximatePln()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("EUR", new NbpExchangeRateResult("EUR", 4.25m, TestDate));
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(1, "PLN", AccountType.CapitalProtected),
            CreateAccount(2, "EUR", AccountType.MarketValued),
        };
        var balances = new Dictionary<int, decimal>
        {
            [1] = 1000m,
            [2] = 200m,
        };

        var result = await service.GetApproximatePlnBalancesAsync(accounts, balances);

        result[1].Should().BeNull();
        result[2].Should().Be(850m);
    }

    [Fact]
    public async Task GetApproximatePlnBalancesAsync_WhenRateIsUnavailable_UsesSoftFallbackWithoutThrowing()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("USD", null);
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(5, "USD", AccountType.MarketValued),
        };
        var balances = new Dictionary<int, decimal>
        {
            [5] = 10m,
        };

        var result = await service.GetApproximatePlnBalancesAsync(accounts, balances);

        result[5].Should().BeNull();
    }

    [Fact]
    public async Task GetApproximatePlnBalancesAsync_WhenMultipleAccountsShareCurrency_CallsNbpClientOncePerCurrency()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("EUR", new NbpExchangeRateResult("EUR", 4m, TestDate));
        client.SetResponse("USD", new NbpExchangeRateResult("USD", 3m, TestDate));
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(1, "EUR", AccountType.CapitalProtected),
            CreateAccount(2, "EUR", AccountType.MarketValued),
            CreateAccount(3, "USD", AccountType.MarketValued),
        };
        var balances = new Dictionary<int, decimal>
        {
            [1] = 2m,
            [2] = 3m,
            [3] = 4m,
        };

        await service.GetApproximatePlnBalancesAsync(accounts, balances);

        client.RequestedCurrencies.Should().BeEquivalentTo(["EUR", "USD"]);
        client.RequestedCurrencies.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetApproximatePlnBalancesAsync_WhenForeignLoanAccountExists_IgnoresItInPlnValuation()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("USD", new NbpExchangeRateResult("USD", 3.9m, TestDate));
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(9, "USD", AccountType.Loan),
        };
        var balances = new Dictionary<int, decimal>
        {
            [9] = 100m,
        };

        var result = await service.GetApproximatePlnBalancesAsync(accounts, balances);

        result[9].Should().BeNull();
        client.RequestedCurrencies.Should().BeEmpty();
    }

    private static readonly DateTime TestDate = new(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc);

    private static Account CreateAccount(int id, string currencyCode, AccountType kind)
    {
        return new Account
        {
            Id = id,
            UserId = "u1",
            Name = $"Account {id}",
            Description = string.Empty,
            CurrencyCode = currencyCode,
            AccountType = kind,
            Liquidity = Liquidity.Instant,
            IsActive = true,
            CreatedAt = TestDate,
        };
    }

    private sealed class StubNbpExchangeRateClient : INbpExchangeRateClient
    {
        private readonly Dictionary<string, NbpExchangeRateResult?> responses = new(StringComparer.OrdinalIgnoreCase);

        public List<string> RequestedCurrencies { get; } = [];

        public Task<NbpExchangeRateResult?> GetRateToPlnAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
        {
            var normalizedCurrencyCode = currencyCode.Trim().ToUpperInvariant();
            RequestedCurrencies.Add(normalizedCurrencyCode);

            responses.TryGetValue(normalizedCurrencyCode, out var result);
            return Task.FromResult(result);
        }

        public void SetResponse(string currencyCode, NbpExchangeRateResult? response)
        {
            responses[currencyCode.Trim().ToUpperInvariant()] = response;
        }
    }
}