using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;
using DtoOperationType = WaAccount.Investments.Dto.OperationType;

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
                [DtoOperationType.ExternalFlow],
                yearB,
                Skip: 0,
                Take: 10),
            CancellationToken.None);

        result.TotalCount.Should().Be(2);
        result.HasMore.Should().BeFalse();
        result.Items.Should().HaveCount(2);
        result.Items.Select(item => item.Type).Should().Equal(DtoOperationType.ExternalFlow, DtoOperationType.ExternalFlow);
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
                [DtoOperationType.ExternalFlow],
                Year: null,
                Skip: 1,
                Take: 2),
            CancellationToken.None);

        result.TotalCount.Should().Be(5);
        result.HasMore.Should().BeTrue();
        result.Items.Should().HaveCount(2);
        result.Items.Select(item => item.Type).Should().Equal(DtoOperationType.ExternalFlow, DtoOperationType.ExternalFlow);
        result.Items[0].Amount.Should().Be(300m);
        result.Items[1].Amount.Should().Be(-15m);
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

    private static InvestmentsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new InvestmentsDbContext(options);
    }
}
