using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;

namespace WaAccount.Investments.Tests.Integration;

public class GetExternalFlowOperationsQueryTests
{
    [Fact]
    public async Task Handle_WhenYearAndTypeFiltersAreProvided_ReturnsFilteredRowsInDescendingChronology()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new InvestmentAccountRepository(dbContext);
        var operationRepository = new InvestmentOperationRepository(dbContext);

        await userRepository.AddAsync("u1", "User One", "github");

        var savings = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "Savings",
            Purpose = string.Empty,
            CurrencyCode = "PLN",
            Kind = InvestmentAccountKind.CapitalProtected,
            Liquidity = InvestmentAccountLiquidity.Instant,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        var loan = await accountRepository.AddAsync(new InvestmentAccount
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

        var yearA = DateTime.UtcNow.Year - 1;
        var yearB = DateTime.UtcNow.Year;

        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Deposit, 100m, new DateTime(yearA, 1, 1, 0, 0, 0, DateTimeKind.Utc), destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanDisbursement, 40m, new DateTime(yearA, 2, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanRepayment, 15m, new DateTime(yearB, 1, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: loan.Id, destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Deposit, 300m, new DateTime(yearB, 2, 1, 0, 0, 0, DateTimeKind.Utc), destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Withdrawal, 25m, new DateTime(yearB, 3, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanDisbursement, 60m, new DateTime(yearB, 4, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);

        var handler = new GetExternalFlowOperationsQueryHandler(operationRepository, accountRepository);

        var result = await handler.Handle(
            new GetExternalFlowOperationsQuery(
                "u1",
                [OperationType.Deposit, OperationType.LoanRepayment],
                yearB,
                Skip: 0,
                Take: 10),
            CancellationToken.None);

        result.TotalCount.Should().Be(2);
        result.HasMore.Should().BeFalse();
        result.Items.Should().HaveCount(2);
        result.Items.Select(item => item.Type).Should().Equal(OperationType.Deposit, OperationType.LoanRepayment);
        result.Items[0].DestinationAccount?.Name.Should().Be("Savings");
        result.Items[1].SourceAccount?.Name.Should().Be("Loan");
    }

    [Fact]
    public async Task Handle_WhenPaginationIsApplied_ComputesHasMoreAndReturnsSlice()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new InvestmentAccountRepository(dbContext);
        var operationRepository = new InvestmentOperationRepository(dbContext);

        await userRepository.AddAsync("u1", "User One", "github");

        var savings = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "Savings",
            Purpose = string.Empty,
            CurrencyCode = "PLN",
            Kind = InvestmentAccountKind.CapitalProtected,
            Liquidity = InvestmentAccountLiquidity.Instant,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        var loan = await accountRepository.AddAsync(new InvestmentAccount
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

        var yearA = DateTime.UtcNow.Year - 1;
        var yearB = DateTime.UtcNow.Year;

        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Deposit, 100m, new DateTime(yearA, 1, 1, 0, 0, 0, DateTimeKind.Utc), destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanDisbursement, 40m, new DateTime(yearA, 2, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanRepayment, 15m, new DateTime(yearB, 1, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: loan.Id, destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Deposit, 300m, new DateTime(yearB, 2, 1, 0, 0, 0, DateTimeKind.Utc), destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanDisbursement, 60m, new DateTime(yearB, 4, 1, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);

        var handler = new GetExternalFlowOperationsQueryHandler(operationRepository, accountRepository);

        var result = await handler.Handle(
            new GetExternalFlowOperationsQuery(
                "u1",
                [OperationType.Deposit, OperationType.LoanDisbursement, OperationType.LoanRepayment],
                Year: null,
                Skip: 1,
                Take: 2),
            CancellationToken.None);

        result.TotalCount.Should().Be(5);
        result.HasMore.Should().BeTrue();
        result.Items.Should().HaveCount(2);
        result.Items.Select(item => item.Type).Should().Equal(OperationType.Deposit, OperationType.LoanRepayment);
    }

    private static async Task AddOperationAsync(
        IInvestmentOperationRepository operationRepository,
        string userId,
        InvestmentOperationType type,
        decimal amount,
        DateTime date,
        int? sourceAccountId = null,
        int? destinationAccountId = null)
    {
        await operationRepository.AddAsync(new InvestmentOperation
        {
            UserId = userId,
            Type = type,
            Amount = amount,
            Date = date,
            SourceAccountId = sourceAccountId,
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
}
