using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Common.Currency;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Unit;

public class AccountBalancePlnValuationServiceTests
{
    [Fact]
    public async Task BuildAsync_WhenForeignCurrencyAccountExists_ReturnsApproximatePlnAndExtendedMainBalance()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("EUR", new NbpExchangeRateResult("EUR", 4.25m, TestDate));
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(1, "PLN", InvestmentAccountKind.CapitalProtected),
            CreateAccount(2, "EUR", InvestmentAccountKind.MarketValued),
        };
        var balances = new Dictionary<int, decimal>
        {
            [1] = 1000m,
            [2] = 200m,
        };

        var result = await service.BuildAsync(accounts, balances, mainBalance: 1000m);

        result.ApproximateBalancePlnByAccountId[1].Should().BeNull();
        result.ApproximateBalancePlnByAccountId[2].Should().Be(850m);
        result.MainBalanceWithEstimatedPln.Should().Be(1850m);
    }

    [Fact]
    public async Task BuildAsync_WhenRateIsUnavailable_UsesSoftFallbackWithoutThrowing()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("USD", null);
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(5, "USD", InvestmentAccountKind.MarketValued),
        };
        var balances = new Dictionary<int, decimal>
        {
            [5] = 10m,
        };

        var result = await service.BuildAsync(accounts, balances, mainBalance: 500m);

        result.ApproximateBalancePlnByAccountId[5].Should().BeNull();
        result.MainBalanceWithEstimatedPln.Should().Be(500m);
    }

    [Fact]
    public async Task BuildAsync_WhenMultipleAccountsShareCurrency_CallsNbpClientOncePerCurrency()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("EUR", new NbpExchangeRateResult("EUR", 4m, TestDate));
        client.SetResponse("USD", new NbpExchangeRateResult("USD", 3m, TestDate));
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(1, "EUR", InvestmentAccountKind.CapitalProtected),
            CreateAccount(2, "EUR", InvestmentAccountKind.MarketValued),
            CreateAccount(3, "USD", InvestmentAccountKind.MarketValued),
        };
        var balances = new Dictionary<int, decimal>
        {
            [1] = 2m,
            [2] = 3m,
            [3] = 4m,
        };

        await service.BuildAsync(accounts, balances, mainBalance: 0m);

        client.RequestedCurrencies.Should().BeEquivalentTo(["EUR", "USD"]);
        client.RequestedCurrencies.Should().HaveCount(2);
    }

    [Fact]
    public async Task BuildAsync_WhenForeignLoanAccountExists_IgnoresItInPlnValuation()
    {
        var client = new StubNbpExchangeRateClient();
        client.SetResponse("USD", new NbpExchangeRateResult("USD", 3.9m, TestDate));
        var service = new AccountBalancePlnValuationService(client, NullLogger<AccountBalancePlnValuationService>.Instance);

        var accounts = new[]
        {
            CreateAccount(9, "USD", InvestmentAccountKind.Loan),
        };
        var balances = new Dictionary<int, decimal>
        {
            [9] = 100m,
        };

        var result = await service.BuildAsync(accounts, balances, mainBalance: 700m);

        result.ApproximateBalancePlnByAccountId[9].Should().BeNull();
        result.MainBalanceWithEstimatedPln.Should().Be(700m);
        client.RequestedCurrencies.Should().BeEmpty();
    }

    private static readonly DateTime TestDate = new(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc);

    private static InvestmentAccount CreateAccount(int id, string currencyCode, InvestmentAccountKind kind)
    {
        return new InvestmentAccount
        {
            Id = id,
            UserId = "u1",
            Name = $"Account {id}",
            Purpose = string.Empty,
            CurrencyCode = currencyCode,
            Kind = kind,
            Liquidity = InvestmentAccountLiquidity.Instant,
            IsArchived = false,
            CreatedAt = TestDate,
            UpdatedAt = TestDate,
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