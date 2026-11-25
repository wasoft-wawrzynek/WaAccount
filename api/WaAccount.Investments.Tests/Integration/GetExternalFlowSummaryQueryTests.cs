using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Integration;

public class GetExternalFlowSummaryQueryTests
{
    [Fact]
    public async Task Handle_WhenExternalOperationsExist_ReturnsTotalsAveragesAndYearlyTrend()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository, accountRepository);

        await userRepository.AddAsync("u1", "User One", "github");

        var savings = await accountRepository.AddAsync(new Account
        {
            UserId = "u1",
            Name = "Savings",
            Description = string.Empty,
            CurrencyCode = "PLN",
            AccountType = AccountType.CapitalProtected,
            Liquidity = Liquidity.Instant,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        var loan = await accountRepository.AddAsync(new Account
        {
            UserId = "u1",
            Name = "Retirement Loan",
            Description = "Bridge",
            CurrencyCode = "PLN",
            AccountType = AccountType.Loan,
            Liquidity = Liquidity.Delayed,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        var currentYear = DateTime.UtcNow.Year;
        var firstYear = currentYear - 2;

        await AddExternalFlowOperationAsync(operationRepository, "u1", 1000m, new DateTime(firstYear, 1, 10, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddTransferOperationAsync(operationRepository, "u1", amount: 200m, new DateTime(firstYear, 3, 10, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);
        await AddTransferOperationAsync(operationRepository, "u1", amount: 50m, new DateTime(firstYear + 1, 1, 10, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: loan.Id, destinationAccountId: savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 300m, new DateTime(firstYear + 1, 6, 10, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", -100m, new DateTime(firstYear + 1, 10, 10, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddTransferOperationAsync(operationRepository, "u1", amount: 100m, new DateTime(firstYear + 1, 12, 10, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);

        var handler = new GetExternalFlowSummaryQueryHandler(operationRepository, accountRepository, ledgerService);

        var result = await handler.Handle(new GetExternalFlowSummaryQuery("u1"), CancellationToken.None);

        result.TotalDeposited.Should().Be(1300m);
        result.TotalNetFlow.Should().Be(1200m);
        result.TotalInLoans.Should().Be(250m);
        result.YearsInAverage.Should().Be(3);
        result.AverageYearlyDeposited.Should().Be(433.33m);
        result.AverageYearlyNetFlow.Should().Be(400m);

        result.YearlyPoints.Should().HaveCount(3);
        result.YearlyPoints.Select(item => item.Year).Should().Equal(firstYear, firstYear + 1, currentYear);
        result.YearlyPoints[0].Deposited.Should().Be(1000m);
        result.YearlyPoints[0].NetFlow.Should().Be(1000m);
        result.YearlyPoints[1].Deposited.Should().Be(300m);
        result.YearlyPoints[1].NetFlow.Should().Be(200m);
        result.YearlyPoints[2].Deposited.Should().Be(0m);
        result.YearlyPoints[2].NetFlow.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_WhenNoExternalOperationsExist_ReturnsZeroesAndEmptyTrend()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository, accountRepository);

        await userRepository.AddAsync("u1", "User One", "github");

        var savings = await accountRepository.AddAsync(new Account
        {
            UserId = "u1",
            Name = "Savings",
            Description = string.Empty,
            CurrencyCode = "PLN",
            AccountType = AccountType.CapitalProtected,
            Liquidity = Liquidity.Instant,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await AddInternalOnlyOperationAsync(
            operationRepository,
            "u1",
            OperationType.IncomeCredit,
            amount: 120m,
            date: new DateTime(DateTime.UtcNow.Year, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            destinationAccountId: savings.Id);

        var handler = new GetExternalFlowSummaryQueryHandler(operationRepository, accountRepository, ledgerService);

        var result = await handler.Handle(new GetExternalFlowSummaryQuery("u1"), CancellationToken.None);

        result.TotalDeposited.Should().Be(0m);
        result.TotalNetFlow.Should().Be(0m);
        result.TotalInLoans.Should().Be(0m);
        result.YearsInAverage.Should().Be(0);
        result.AverageYearlyDeposited.Should().Be(0m);
        result.AverageYearlyNetFlow.Should().Be(0m);
        result.YearlyPoints.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenStoredOperationIsInFutureYear_IncludesThatYearInsteadOfThrowing()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository, accountRepository);

        await userRepository.AddAsync("u1", "User One", "github");

        var savings = await accountRepository.AddAsync(new Account
        {
            UserId = "u1",
            Name = "Savings",
            Description = string.Empty,
            CurrencyCode = "PLN",
            AccountType = AccountType.CapitalProtected,
            Liquidity = Liquidity.Instant,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        var currentYear = DateTime.UtcNow.Year;
        await AddExternalFlowOperationAsync(operationRepository, "u1", 100m, new DateTime(currentYear, 1, 10, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 50m, new DateTime(currentYear + 1, 1, 2, 0, 0, 0, DateTimeKind.Utc), savings.Id);

        var handler = new GetExternalFlowSummaryQueryHandler(operationRepository, accountRepository, ledgerService);

        var result = await handler.Handle(new GetExternalFlowSummaryQuery("u1"), CancellationToken.None);

        result.YearlyPoints.Select(item => item.Year).Should().Equal(currentYear, currentYear + 1);
        result.YearlyPoints[1].Deposited.Should().Be(50m);
    }

    private static async Task AddExternalFlowOperationAsync(
        IOperationRepository operationRepository,
        string userId,
        decimal signedAmount,
        DateTime date,
        int accountId)
    {
        if (signedAmount == 0)
        {
            throw new InvalidOperationException("External-flow amount cannot be zero.");
        }

        await operationRepository.AddAsync(new Operation
        {
            UserId = userId,
            Type = OperationType.ExternalFlow,
            Date = date,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = accountId,
                    Amount = signedAmount,
                }
            ],
            ExternalOperationEntries =
            [
                new ExternalOperationEntry
                {
                    Amount = signedAmount,
                    CurrencyCode = "PLN",
                }
            ],
        });
    }

    private static async Task AddTransferOperationAsync(
        IOperationRepository operationRepository,
        string userId,
        decimal amount,
        DateTime date,
        int sourceAccountId,
        int destinationAccountId)
    {
        await operationRepository.AddAsync(new Operation
        {
            UserId = userId,
            Type = OperationType.Transfer,
            Date = date,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = sourceAccountId,
                    Amount = -amount,
                },
                new InternalOperationEntry
                {
                    AccountId = destinationAccountId,
                    Amount = amount,
                }
            ],
            ExternalOperationEntries = [],
        });
    }

    private static async Task AddInternalOnlyOperationAsync(
        IOperationRepository operationRepository,
        string userId,
        OperationType type,
        decimal amount,
        DateTime date,
        int destinationAccountId)
    {
        if (type != OperationType.IncomeCredit && type != OperationType.LoanInterestAccrual && type != OperationType.MarketValuationAdjustment)
        {
            throw new InvalidOperationException($"Unsupported operation type {type} in test setup.");
        }

        await operationRepository.AddAsync(new Operation
        {
            UserId = userId,
            Type = type,
            Date = date,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = destinationAccountId,
                    Amount = amount,
                }
            ],
            ExternalOperationEntries = [],
        });
    }

    private static InvestmentsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new InvestmentsDbContext(options);
    }
}
