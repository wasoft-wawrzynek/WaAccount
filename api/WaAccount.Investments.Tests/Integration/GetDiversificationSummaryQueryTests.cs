using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Integration;

public class GetDiversificationSummaryQueryTests
{
    [Fact]
    public async Task Handle_WhenAccountsAreMixed_ReturnsServerComputedBreakdownAndExcludesLoans()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new InvestmentAccountRepository(dbContext);
        var operationRepository = new InvestmentOperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository, accountRepository);
        var valuationService = new StubAccountBalancePlnValuationService(new Dictionary<int, decimal?>
        {
            [2] = 4500m,
        });

        await userRepository.AddAsync("u1", "User One", "github");

        var instantPln = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "Savings PLN",
            Purpose = string.Empty,
            CurrencyCode = "PLN",
            Kind = InvestmentAccountKind.CapitalProtected,
            Liquidity = InvestmentAccountLiquidity.Instant,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        var delayedEur = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "ETF EUR",
            Purpose = string.Empty,
            CurrencyCode = "eur",
            Kind = InvestmentAccountKind.MarketValued,
            Liquidity = InvestmentAccountLiquidity.Delayed,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        var retirementUsdWithoutValuation = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "Retirement USD",
            Purpose = string.Empty,
            CurrencyCode = "USD",
            Kind = InvestmentAccountKind.CapitalProtected,
            Liquidity = InvestmentAccountLiquidity.LockedUntilRetirement,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        _ = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "Loan",
            Purpose = "Bridge",
            CurrencyCode = "PLN",
            Kind = InvestmentAccountKind.Loan,
            Liquidity = InvestmentAccountLiquidity.Delayed,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        await AddDepositAsync(operationRepository, "u1", instantPln.Id, amount: 1200m);
        await AddDepositAsync(operationRepository, "u1", delayedEur.Id, amount: 1000m);
        await AddDepositAsync(operationRepository, "u1", retirementUsdWithoutValuation.Id, amount: 800m);

        var handler = new GetDiversificationSummaryQueryHandler(accountRepository, ledgerService, valuationService);

        var result = await handler.Handle(new GetDiversificationSummaryQuery("u1"), CancellationToken.None);

        result.AccountCount.Should().Be(3);
        result.ValuedAccountCount.Should().Be(2);
        result.TotalValuedPln.Should().Be(5700m);

        result.AvailabilityCategories.Should().HaveCount(3);
        result.AvailabilityCategories[0].Liquidity.Should().Be(AccountLiquidity.Instant);
        result.AvailabilityCategories[0].Breakdown.ValuePln.Should().Be(1200m);
        result.AvailabilityCategories[0].Breakdown.Share.Should().BeApproximately(1200m / 5700m, 0.0000001m);

        result.AvailabilityCategories[1].Liquidity.Should().Be(AccountLiquidity.Delayed);
        result.AvailabilityCategories[1].Breakdown.ValuePln.Should().Be(4500m);

        result.AvailabilityCategories[2].Liquidity.Should().Be(AccountLiquidity.LockedUntilRetirement);
        result.AvailabilityCategories[2].Breakdown.ValuePln.Should().Be(0m);

        result.CurrencyCategories.Select(item => item.CurrencyCode).Should().Equal("EUR", "PLN", "USD");
        result.CurrencyCategories.First(item => item.CurrencyCode == "EUR").Breakdown.ValuePln.Should().Be(4500m);
        result.CurrencyCategories.First(item => item.CurrencyCode == "USD").Breakdown.Share.Should().Be(0m);

        result.MarketInfluenceCategories.Should().HaveCount(2);
        result.MarketInfluenceCategories[0].MarketInfluence.Should().Be(MarketInfluence.InterestBased);
        result.MarketInfluenceCategories[0].Breakdown.ValuePln.Should().Be(1200m);
        result.MarketInfluenceCategories[1].MarketInfluence.Should().Be(MarketInfluence.MarketIndexed);
        result.MarketInfluenceCategories[1].Breakdown.ValuePln.Should().Be(4500m);

        result.UnvaluedAccounts.Should().HaveCount(1);
        result.UnvaluedAccounts[0].Name.Should().Be("Retirement USD");
        result.UnvaluedAccounts[0].ValueForSharePln.Should().BeNull();
    }

    private static async Task AddDepositAsync(
        IInvestmentOperationRepository operationRepository,
        string userId,
        int destinationAccountId,
        decimal amount)
    {
        await operationRepository.AddAsync(new InvestmentOperation
        {
            UserId = userId,
            Type = InvestmentOperationType.Deposit,
            Amount = amount,
            Date = DateTime.UtcNow,
            DestinationAccountId = destinationAccountId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });
    }

    private static InvestmentsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new InvestmentsDbContext(options);
    }

    private sealed class StubAccountBalancePlnValuationService(IReadOnlyDictionary<int, decimal?> accountBalances) : IAccountBalancePlnValuationService
    {
        public Task<AccountBalancePlnValuation> BuildAsync(
            IReadOnlyCollection<InvestmentAccount> accounts,
            IReadOnlyDictionary<int, decimal> accountBalancesById,
            decimal mainBalance,
            CancellationToken cancellationToken = default)
        {
            var balances = accounts
                .ToDictionary(
                    account => account.Id,
                    account => accountBalances.TryGetValue(account.Id, out var value) ? value : null);

            return Task.FromResult(new AccountBalancePlnValuation
            {
                AccountBalances = balances,
                MainBalance = mainBalance,
            });
        }
    }
}
