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
        var accountRepository = new InvestmentAccountRepository(dbContext);
        var operationRepository = new InvestmentOperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository, accountRepository);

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
            Name = "Retirement Loan",
            Purpose = "Bridge",
            CurrencyCode = "PLN",
            Kind = InvestmentAccountKind.Loan,
            Liquidity = InvestmentAccountLiquidity.Delayed,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });

        var currentYear = DateTime.UtcNow.Year;
        var firstYear = currentYear - 2;

        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Deposit, amount: 1000m, new DateTime(firstYear, 1, 10, 0, 0, 0, DateTimeKind.Utc), destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanDisbursement, amount: 200m, new DateTime(firstYear, 3, 10, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanRepayment, amount: 50m, new DateTime(firstYear + 1, 1, 10, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: loan.Id, destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.Deposit, amount: 300m, new DateTime(firstYear + 1, 6, 10, 0, 0, 0, DateTimeKind.Utc), destinationAccountId: savings.Id);
        await AddOperationAsync(operationRepository, "u1", InvestmentOperationType.LoanDisbursement, amount: 100m, new DateTime(firstYear + 1, 12, 10, 0, 0, 0, DateTimeKind.Utc), sourceAccountId: savings.Id, destinationAccountId: loan.Id);

        var handler = new GetExternalFlowSummaryQueryHandler(operationRepository, accountRepository, ledgerService);

        var result = await handler.Handle(new GetExternalFlowSummaryQuery("u1"), CancellationToken.None);

        result.TotalDeposited.Should().Be(1300m);
        result.TotalNetFlow.Should().Be(1050m);
        result.TotalInLoans.Should().Be(250m);
        result.YearsInAverage.Should().Be(3);
        result.AverageYearlyDeposited.Should().Be(433.33m);
        result.AverageYearlyNetFlow.Should().Be(350m);

        result.YearlyPoints.Should().HaveCount(3);
        result.YearlyPoints.Select(item => item.Year).Should().Equal(firstYear, firstYear + 1, currentYear);
        result.YearlyPoints[0].Deposited.Should().Be(1000m);
        result.YearlyPoints[0].NetFlow.Should().Be(800m);
        result.YearlyPoints[1].Deposited.Should().Be(300m);
        result.YearlyPoints[1].NetFlow.Should().Be(250m);
        result.YearlyPoints[2].Deposited.Should().Be(0m);
        result.YearlyPoints[2].NetFlow.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_WhenNoExternalOperationsExist_ReturnsZeroesAndEmptyTrend()
    {
        await using var dbContext = CreateDbContext();
        var userRepository = new UserRepository(dbContext);
        var accountRepository = new InvestmentAccountRepository(dbContext);
        var operationRepository = new InvestmentOperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository, accountRepository);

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

        await AddOperationAsync(
            operationRepository,
            "u1",
            InvestmentOperationType.IncomeCredit,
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
