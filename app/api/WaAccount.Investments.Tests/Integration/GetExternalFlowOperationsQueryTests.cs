using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;
using DtoAccountKind = WaAccount.Investments.Dto.AccountKind;
using DtoExternalFlowBusinessType = WaAccount.Investments.Dto.ExternalOperationType;

namespace WaAccount.Investments.Tests.Integration;

public class GetExternalFlowOperationsQueryTests
{
    [Fact]
    public async Task Handle_WhenYearAndTypeFiltersAreProvided_ReturnsFilteredRowsInDescendingChronology()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);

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

        var yearA = DateTime.UtcNow.Year - 1;
        var yearB = DateTime.UtcNow.Year;

        await AddExternalFlowOperationAsync(operationRepository, "u1", 100m, new DateTime(yearA, 1, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 300m, new DateTime(yearB, 2, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", -25m, new DateTime(yearB, 3, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);

        var handler = new GetExternalFlowOperationsQueryHandler(operationRepository, accountRepository);

        var result = await handler.Handle(
            new GetExternalFlowOperationsQuery(
                "u1",
                [DtoExternalFlowBusinessType.Deposit, DtoExternalFlowBusinessType.Withdrawal],
                yearB,
                Skip: 0,
                Take: 10),
            CancellationToken.None);

        result.TotalCount.Should().Be(2);
        result.HasMore.Should().BeFalse();
        result.Items.Should().HaveCount(2);
        result.Items.Select(item => item.Type).Should().Equal(DtoExternalFlowBusinessType.Withdrawal, DtoExternalFlowBusinessType.Deposit);
        result.Items[0].Amount.Should().Be(-25m);
        result.Items[0].SourceAccount?.Name.Should().Be("Savings");
        result.Items[0].DestinationAccount.Should().BeNull();
        result.Items[1].Amount.Should().Be(300m);
        result.Items[1].DestinationAccount?.Name.Should().Be("Savings");
        result.Items[1].SourceAccount.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenPaginationIsApplied_ComputesHasMoreAndReturnsSlice()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);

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

        var yearA = DateTime.UtcNow.Year - 1;
        var yearB = DateTime.UtcNow.Year;

        await AddExternalFlowOperationAsync(operationRepository, "u1", 100m, new DateTime(yearA, 1, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 40m, new DateTime(yearA, 2, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", -15m, new DateTime(yearB, 1, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 300m, new DateTime(yearB, 2, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", -60m, new DateTime(yearB, 4, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);

        var handler = new GetExternalFlowOperationsQueryHandler(operationRepository, accountRepository);

        var result = await handler.Handle(
            new GetExternalFlowOperationsQuery(
                "u1",
                [DtoExternalFlowBusinessType.Deposit, DtoExternalFlowBusinessType.Withdrawal],
                Year: null,
                Skip: 1,
                Take: 2),
            CancellationToken.None);

        result.TotalCount.Should().Be(5);
        result.HasMore.Should().BeTrue();
        result.Items.Should().HaveCount(2);
        result.Items[0].Amount.Should().Be(300m);
        result.Items[1].Amount.Should().Be(-15m);
    }

    [Fact]
    public async Task Handle_WhenLoanTransferBusinessFiltersAreProvided_ReturnsOnlyMatchingLoanFlows()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);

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

        var loanAccount = await accountRepository.AddAsync(new Account
        {
            UserId = "u1",
            Name = "Self loan",
            Description = string.Empty,
            CurrencyCode = "PLN",
            AccountType = AccountType.Loan,
            Liquidity = Liquidity.Delayed,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await AddTransferOperationAsync(operationRepository, "u1", 800m, 800m, new DateTime(2025, 7, 12, 0, 0, 0, DateTimeKind.Utc), savings.Id, loanAccount.Id);
        await AddTransferOperationAsync(operationRepository, "u1", 500m, 500m, new DateTime(2025, 8, 12, 0, 0, 0, DateTimeKind.Utc), loanAccount.Id, savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 300m, new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), savings.Id);

        var handler = new GetExternalFlowOperationsQueryHandler(operationRepository, accountRepository);

        var disbursements = await handler.Handle(
            new GetExternalFlowOperationsQuery(
                "u1",
                [DtoExternalFlowBusinessType.LoanDisbursement],
                Year: null,
                Skip: 0,
                Take: 10),
            CancellationToken.None);

        disbursements.TotalCount.Should().Be(1);
        disbursements.Items.Should().HaveCount(1);
        disbursements.Items[0].Type.Should().Be(DtoExternalFlowBusinessType.LoanDisbursement);
        disbursements.Items[0].Amount.Should().Be(-800m);
        disbursements.Items[0].SourceAccount?.Name.Should().Be("Savings");
        disbursements.Items[0].SourceAccount?.Kind.Should().Be(DtoAccountKind.CapitalProtected);
        disbursements.Items[0].DestinationAccount?.Name.Should().Be("Self loan");
        disbursements.Items[0].DestinationAccount?.Kind.Should().Be(DtoAccountKind.Loan);

        var repayments = await handler.Handle(
            new GetExternalFlowOperationsQuery(
                "u1",
                [DtoExternalFlowBusinessType.LoanRepayment],
                Year: null,
                Skip: 0,
                Take: 10),
            CancellationToken.None);

        repayments.TotalCount.Should().Be(1);
        repayments.Items.Should().HaveCount(1);
        repayments.Items[0].Type.Should().Be(DtoExternalFlowBusinessType.LoanRepayment);
        repayments.Items[0].Amount.Should().Be(500m);
        repayments.Items[0].SourceAccount?.Name.Should().Be("Self loan");
        repayments.Items[0].SourceAccount?.Kind.Should().Be(DtoAccountKind.Loan);
        repayments.Items[0].DestinationAccount?.Name.Should().Be("Savings");
        repayments.Items[0].DestinationAccount?.Kind.Should().Be(DtoAccountKind.CapitalProtected);
    }

    [Fact]
    public async Task Handle_DatabaseKindFilterAgreesWithClassification_AndPagesExcludePlainTransfers()
    {
        await using var dbContext = CreateDbContext();
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);
        await new UserRepository(dbContext).AddAsync("u1", "User One", "github");

        var savings = await accountRepository.AddAsync(CreateAccount("Savings", AccountType.CapitalProtected));
        var broker = await accountRepository.AddAsync(CreateAccount("Broker", AccountType.MarketValued));
        var loan = await accountRepository.AddAsync(CreateAccount("Self loan", AccountType.Loan));

        var day = 1;
        DateTime NextDay() => new(2025, 3, day++, 0, 0, 0, DateTimeKind.Utc);

        await AddExternalFlowOperationAsync(operationRepository, "u1", 1000m, NextDay(), savings.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 500m, NextDay(), broker.Id);
        await AddTransferOperationAsync(operationRepository, "u1", 100m, 100m, NextDay(), savings.Id, broker.Id); // plain transfer
        await AddExternalFlowOperationAsync(operationRepository, "u1", -50m, NextDay(), savings.Id);
        await AddTransferOperationAsync(operationRepository, "u1", 200m, 200m, NextDay(), savings.Id, loan.Id);
        await AddTransferOperationAsync(operationRepository, "u1", 30m, 30m, NextDay(), broker.Id, savings.Id); // plain transfer
        await AddTransferOperationAsync(operationRepository, "u1", 80m, 80m, NextDay(), loan.Id, broker.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", -20m, NextDay(), broker.Id);
        await AddExternalFlowOperationAsync(operationRepository, "u1", 300m, NextDay(), savings.Id);

        var handler = new GetExternalFlowOperationsQueryHandler(operationRepository, accountRepository);

        var expectedCounts = new Dictionary<DtoExternalFlowBusinessType, int>
        {
            [DtoExternalFlowBusinessType.Deposit] = 3,
            [DtoExternalFlowBusinessType.Withdrawal] = 2,
            [DtoExternalFlowBusinessType.LoanDisbursement] = 1,
            [DtoExternalFlowBusinessType.LoanRepayment] = 1,
        };

        foreach (var (type, expectedCount) in expectedCounts)
        {
            var result = await handler.Handle(new GetExternalFlowOperationsQuery("u1", [type], Year: null, Skip: 0, Take: 50), CancellationToken.None);

            result.TotalCount.Should().Be(expectedCount, $"{type} filtered in the database");
            result.Items.Should().HaveCount(expectedCount).And.OnlyContain(item => item.Type == type);
        }

        var collected = new List<int>();
        for (var skip = 0; ; skip += 3)
        {
            var page = await handler.Handle(new GetExternalFlowOperationsQuery("u1", [], Year: null, Skip: skip, Take: 3), CancellationToken.None);
            page.TotalCount.Should().Be(7);
            page.Items.Should().HaveCount(Math.Min(3, 7 - skip));
            collected.AddRange(page.Items.Select(item => item.Id));

            if (!page.HasMore)
            {
                break;
            }
        }

        collected.Should().HaveCount(7).And.OnlyHaveUniqueItems();
    }

    private static Account CreateAccount(string name, AccountType type) => new()
    {
        UserId = "u1",
        Name = name,
        Description = string.Empty,
        CurrencyCode = "PLN",
        AccountType = type,
        Liquidity = Liquidity.Instant,
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
    };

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
            Type = DbOperationType.ExternalFlow,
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
        decimal sourceAmount,
        decimal destinationAmount,
        DateTime date,
        int sourceAccountId,
        int destinationAccountId)
    {
        if (sourceAmount <= 0)
        {
            throw new InvalidOperationException("Source transfer amount must be greater than zero.");
        }

        if (destinationAmount <= 0)
        {
            throw new InvalidOperationException("Destination transfer amount must be greater than zero.");
        }

        await operationRepository.AddAsync(new Operation
        {
            UserId = userId,
            Type = DbOperationType.Transfer,
            Date = date,
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = sourceAccountId,
                    Amount = -sourceAmount,
                },
                new InternalOperationEntry
                {
                    AccountId = destinationAccountId,
                    Amount = destinationAmount,
                }
            ],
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
