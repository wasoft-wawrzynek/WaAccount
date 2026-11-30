using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Tests.Integration;

/// <summary>
/// Account rules that depend on the stored accounts (kind, currency) and are therefore checked in the command handlers.
/// </summary>
public class OperationAccountRulesTests : IAsyncDisposable
{
    private static readonly DateTime Date = new(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

    private readonly InvestmentsDbContext dbContext = new(new DbContextOptionsBuilder<InvestmentsDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
        .Options);

    private AccountRepository Accounts => new(dbContext);

    private OperationRepository Operations => new(dbContext);

    [Fact]
    public async Task CreateIncomeCredit_WhenDestinationIsNotCapitalProtected_Throws()
    {
        var destination = await AddAccountAsync(AccountType.MarketValued, "PLN");
        var handler = new CreateIncomeCreditCommandHandler(Accounts, Operations, NullLogger<CreateIncomeCreditCommandHandler>.Instance);

        var action = () => handler.Handle(
            new CreateIncomeCreditCommand("u1", new IncomeCreditOperationRequest { Amount = 10m, Date = Date, DestinationAccountId = destination.Id }),
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("*must be a capital protected account*");
    }

    [Fact]
    public async Task CreateTransfer_WhenCurrenciesDifferAndDestinationAmountMissing_Throws()
    {
        var source = await AddAccountAsync(AccountType.CapitalProtected, "PLN");
        var destination = await AddAccountAsync(AccountType.MarketValued, "USD");

        var action = () => CreateTransferAsync(source, destination, destinationAmount: null);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("*DestinationAmount is required when transfer currencies differ*");
    }

    [Fact]
    public async Task CreateTransfer_WhenCurrenciesAreSameAndDestinationAmountProvided_Throws()
    {
        var source = await AddAccountAsync(AccountType.CapitalProtected, "PLN");
        var destination = await AddAccountAsync(AccountType.MarketValued, "PLN");

        var action = () => CreateTransferAsync(source, destination, destinationAmount: 123m);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("*DestinationAmount must be empty when transfer currencies are identical*");
    }

    [Fact]
    public async Task CreateExternalFlow_WhenAccountCurrencyDiffersFromPlnAndDestinationAmountMissing_Throws()
    {
        var destination = await AddAccountAsync(AccountType.MarketValued, "EUR");

        var action = () => CreateDepositAsync(destination, destinationAmount: null);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("*DestinationAmount is required when external-flow account currency differs from PLN*");
    }

    [Fact]
    public async Task CreateExternalFlow_WhenAccountIsInPlnAndDestinationAmountProvided_Throws()
    {
        var destination = await AddAccountAsync(AccountType.CapitalProtected, "PLN");

        var action = () => CreateDepositAsync(destination, destinationAmount: 123m);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("*DestinationAmount must be empty when external-flow account is in PLN*");
    }

    [Fact]
    public async Task CreateExternalFlow_WhenAccountIsLoan_Throws()
    {
        var destination = await AddAccountAsync(AccountType.Loan, "PLN");

        var action = () => CreateDepositAsync(destination, destinationAmount: null);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("Destination account for external flow cannot be a loan account.");
    }

    public ValueTask DisposeAsync() => dbContext.DisposeAsync();

    private Task<int> CreateTransferAsync(Account source, Account destination, decimal? destinationAmount) =>
        new CreateTransferCommandHandler(Accounts, Operations, NullLogger<CreateTransferCommandHandler>.Instance).Handle(
            new CreateTransferCommand("u1", new TransferOperationRequest
            {
                Amount = 10m,
                DestinationAmount = destinationAmount,
                Date = Date,
                SourceAccountId = source.Id,
                DestinationAccountId = destination.Id,
            }),
            CancellationToken.None);

    private Task<int> CreateDepositAsync(Account destination, decimal? destinationAmount) =>
        new CreateExternalFlowCommandHandler(Accounts, Operations, NullLogger<CreateExternalFlowCommandHandler>.Instance).Handle(
            new CreateExternalFlowCommand("u1", new ExternalFlowOperationRequest
            {
                Amount = 10m,
                DestinationAmount = destinationAmount,
                Date = Date,
                DestinationAccountId = destination.Id,
            }),
            CancellationToken.None);

    private Task<Account> AddAccountAsync(AccountType type, string currencyCode) => Accounts.AddAsync(new Account
    {
        UserId = "u1",
        Name = $"{type} {currencyCode}",
        Description = string.Empty,
        CurrencyCode = currencyCode,
        AccountType = type,
        Liquidity = Liquidity.Instant,
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
    });
}
