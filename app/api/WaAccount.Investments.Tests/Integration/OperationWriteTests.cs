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

/// <summary>
/// Successful create/update paths: the operation that passed the ledger check is the one that gets saved.
/// </summary>
public class OperationWriteTests : IAsyncDisposable
{
    private readonly InvestmentsDbContext dbContext = new(new DbContextOptionsBuilder<InvestmentsDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
        .Options);

    private AccountRepository Accounts => new(dbContext);

    private OperationRepository Operations => new(dbContext);

    [Fact]
    public async Task CreateTransfer_SavesOperationWithItsEntries()
    {
        var savings = await AddAccountAsync(AccountType.CapitalProtected);
        var broker = await AddAccountAsync(AccountType.MarketValued);
        var depositId = await DepositAsync(savings, 1000m, Day(1));

        var transferId = await new CreateTransferCommandHandler(Accounts, Operations, NullLogger<CreateTransferCommandHandler>.Instance).Handle(
            new CreateTransferCommand("u1", new TransferOperationRequest
            {
                Amount = 300m,
                Date = Day(2),
                SourceAccountId = savings.Id,
                DestinationAccountId = broker.Id,
                Notes = "  rebalance  ",
            }),
            CancellationToken.None);

        transferId.Should().BeGreaterThan(0).And.NotBe(depositId);
        var transfer = await LoadAsync(transferId);
        transfer.Type.Should().Be(OperationType.Transfer);
        transfer.Description.Should().Be("rebalance");
        transfer.InternalOperationEntries.Select(entry => (entry.AccountId, entry.Amount))
            .Should().BeEquivalentTo([(savings.Id, -300m), (broker.Id, 300m)]);

        var state = await BuildLedgerAsync();
        state.AccountBalances[savings.Id].Should().Be(700m);
        state.AccountBalances[broker.Id].Should().Be(300m);
    }

    [Fact]
    public async Task CreateMarketValuationAdjustment_SavesDeltaFromBalanceBeforeIt()
    {
        var broker = await AddAccountAsync(AccountType.MarketValued);
        await DepositAsync(broker, 1000m, Day(1));

        var valuationId = await new CreateMarketValuationAdjustmentCommandHandler(Accounts, Operations, NullLogger<CreateMarketValuationAdjustmentCommandHandler>.Instance).Handle(
            new CreateMarketValuationAdjustmentCommand("u1", new MarketValuationAdjustmentOperationRequest
            {
                CurrentAccountValue = 1200m,
                Date = Day(2),
                DestinationAccountId = broker.Id,
            }),
            CancellationToken.None);

        var valuation = await LoadAsync(valuationId);
        valuation.InternalOperationEntries.Should().ContainSingle().Which.Amount.Should().Be(200m);
        (await BuildLedgerAsync()).AccountBalances[broker.Id].Should().Be(1200m);
    }

    [Fact]
    public async Task UpdateIncomeCredit_ReplacesItsEntriesAndKeepsCreatedAt()
    {
        var savings = await AddAccountAsync(AccountType.CapitalProtected);
        var incomeId = await new CreateIncomeCreditCommandHandler(Accounts, Operations, NullLogger<CreateIncomeCreditCommandHandler>.Instance).Handle(
            new CreateIncomeCreditCommand("u1", new IncomeCreditOperationRequest { Amount = 10m, Date = Day(1), DestinationAccountId = savings.Id }),
            CancellationToken.None);
        var createdAt = (await LoadAsync(incomeId)).CreatedAt;

        await new UpdateIncomeCreditCommandHandler(Accounts, Operations, NullLogger<UpdateIncomeCreditCommandHandler>.Instance).Handle(
            new UpdateIncomeCreditCommand(incomeId, "u1", new IncomeCreditOperationRequest { Amount = 25m, Date = Day(3), DestinationAccountId = savings.Id }),
            CancellationToken.None);

        var income = await LoadAsync(incomeId);
        income.Date.Should().Be(Day(3));
        income.CreatedAt.Should().Be(createdAt);
        income.InternalOperationEntries.Should().ContainSingle().Which.Amount.Should().Be(25m);
    }

    public ValueTask DisposeAsync() => dbContext.DisposeAsync();

    private static DateTime Day(int day) => new(2026, 1, day, 0, 0, 0, DateTimeKind.Utc);

    private Task<int> DepositAsync(Account account, decimal amount, DateTime date) =>
        new CreateExternalFlowCommandHandler(Accounts, Operations, NullLogger<CreateExternalFlowCommandHandler>.Instance).Handle(
            new CreateExternalFlowCommand("u1", new ExternalFlowOperationRequest { Amount = amount, Date = date, DestinationAccountId = account.Id }),
            CancellationToken.None);

    private Task<Operation> LoadAsync(int operationId) => dbContext.Operations
        .AsNoTracking()
        .Include(item => item.InternalOperationEntries)
        .SingleAsync(item => item.Id == operationId);

    private async Task<LedgerState> BuildLedgerAsync() =>
        LedgerState.Build(await Operations.GetByUserIdAsync("u1"), await Accounts.GetByUserIdAsync("u1", includeInactive: true));

    private Task<Account> AddAccountAsync(AccountType type) => Accounts.AddAsync(new Account
    {
        UserId = "u1",
        Name = type.ToString(),
        Description = string.Empty,
        CurrencyCode = "PLN",
        AccountType = type,
        Liquidity = Liquidity.Instant,
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
    });
}
