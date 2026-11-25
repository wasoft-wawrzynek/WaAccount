using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;
using OperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Tests.Integration;

public class MarketValuationRebalanceCommandTests
{
    [Fact]
    public async Task UpdatingEarlierDeposit_KeepsValuationValue_EvenWhenOldDeltaWouldGoNegative()
    {
        // Deposit 2000, valuation to 1100 (stored -900). Correcting the deposit to 500 used to fail
        // the negative-balance check (500 - 900); now the valuation's delta becomes +600.
        await using var fixture = await Fixture.CreateAsync();
        var deposit = await fixture.AddDepositAsync(2000m, Day(1));
        var valuation = await fixture.AddValuationAsync(delta: -900m, Day(2));

        var handler = new UpdateExternalFlowCommandHandler(
            fixture.Accounts, fixture.Operations, fixture.Ledger, NullLogger<UpdateExternalFlowCommandHandler>.Instance);
        await handler.Handle(
            new UpdateExternalFlowCommand(deposit.Id, "u1", new ExternalFlowOperationRequest
            {
                Amount = 500m,
                Date = Day(1),
                DestinationAccountId = fixture.Broker.Id,
            }),
            CancellationToken.None);

        (await fixture.EntryAmountAsync(valuation.Id)).Should().Be(600m);
        (await fixture.BrokerBalanceAsync()).Should().Be(1100m);
    }

    [Fact]
    public async Task DeletingEarlierDeposit_KeepsValuationValue()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.AddDepositAsync(1000m, Day(1));
        var secondDeposit = await fixture.AddDepositAsync(500m, Day(2));
        var valuation = await fixture.AddValuationAsync(delta: -400m, Day(3)); // value 1100

        var handler = new DeleteOperationCommandHandler(
            fixture.Operations, fixture.Accounts, fixture.Ledger, NullLogger<DeleteOperationCommandHandler>.Instance);
        await handler.Handle(new DeleteOperationCommand(secondDeposit.Id, "u1"), CancellationToken.None);

        (await fixture.EntryAmountAsync(valuation.Id)).Should().Be(100m);
        (await fixture.BrokerBalanceAsync()).Should().Be(1100m);
    }

    [Fact]
    public async Task UpdatingEarlierDeposit_CanBringValuationDeltaToZero()
    {
        await using var fixture = await Fixture.CreateAsync();
        var deposit = await fixture.AddDepositAsync(1000m, Day(1));
        var valuation = await fixture.AddValuationAsync(delta: 100m, Day(2)); // value 1100

        var handler = new UpdateExternalFlowCommandHandler(
            fixture.Accounts, fixture.Operations, fixture.Ledger, NullLogger<UpdateExternalFlowCommandHandler>.Instance);
        await handler.Handle(
            new UpdateExternalFlowCommand(deposit.Id, "u1", new ExternalFlowOperationRequest
            {
                Amount = 1100m,
                Date = Day(1),
                DestinationAccountId = fixture.Broker.Id,
            }),
            CancellationToken.None);

        (await fixture.EntryAmountAsync(valuation.Id)).Should().Be(0m);
        (await fixture.BrokerBalanceAsync()).Should().Be(1100m);
    }

    private static DateTime Day(int day) => new(2026, 1, day, 0, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly InvestmentsDbContext dbContext;

        private Fixture(InvestmentsDbContext dbContext)
        {
            this.dbContext = dbContext;
            Accounts = new AccountRepository(dbContext);
            Operations = new OperationRepository(dbContext);
            Ledger = new InvestmentsLedgerService(Operations, Accounts);
        }

        public AccountRepository Accounts { get; }

        public OperationRepository Operations { get; }

        public InvestmentsLedgerService Ledger { get; }

        public Account Broker { get; private set; } = null!;

        public static async Task<Fixture> CreateAsync()
        {
            var fixture = new Fixture(new InvestmentsDbContext(new DbContextOptionsBuilder<InvestmentsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options));

            await new UserRepository(fixture.dbContext).AddAsync("u1", "User One", "github");
            fixture.Broker = await fixture.Accounts.AddAsync(new Account
            {
                UserId = "u1",
                Name = "Broker",
                Description = string.Empty,
                CurrencyCode = "PLN",
                AccountType = AccountType.MarketValued,
                Liquidity = Liquidity.Instant,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            });

            return fixture;
        }

        public Task<Operation> AddDepositAsync(decimal amount, DateTime date) => Operations.AddAsync(new Operation
        {
            UserId = "u1",
            Type = OperationType.ExternalFlow,
            Date = date,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries = [new InternalOperationEntry { AccountId = Broker.Id, Amount = amount }],
            ExternalOperationEntries = [new ExternalOperationEntry { Amount = amount, CurrencyCode = "PLN" }],
        });

        public Task<Operation> AddValuationAsync(decimal delta, DateTime date) => Operations.AddAsync(new Operation
        {
            UserId = "u1",
            Type = OperationType.MarketValuationAdjustment,
            Date = date,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries = [new InternalOperationEntry { AccountId = Broker.Id, Amount = delta }],
            ExternalOperationEntries = [],
        });

        public Task<decimal> EntryAmountAsync(int operationId) => dbContext.InternalOperationEntries
            .AsNoTracking()
            .Where(item => item.OperationId == operationId)
            .Select(item => item.Amount)
            .SingleAsync();

        public async Task<decimal> BrokerBalanceAsync()
        {
            var state = await Ledger.BuildStateAsync("u1");
            return state.AccountBalances[Broker.Id];
        }

        public ValueTask DisposeAsync() => dbContext.DisposeAsync();
    }
}
