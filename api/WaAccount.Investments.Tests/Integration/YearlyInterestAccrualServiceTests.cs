using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WaAccount.Investments.Configuration;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Integration;

public class YearlyInterestAccrualServiceTests
{
    [Fact]
    public async Task AccrueForYearAsync_WhenCalledTwiceForSameYear_RemainsIdempotent()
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
            UpdatedAt = DateTime.UtcNow
        });

        var loan = await accountRepository.AddAsync(new InvestmentAccount
        {
            UserId = "u1",
            Name = "Emergency Loan",
            Purpose = "Unexpected expense",
            CurrencyCode = "PLN",
            Kind = InvestmentAccountKind.Loan,
            Liquidity = InvestmentAccountLiquidity.Delayed,
            IsArchived = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await operationRepository.AddAsync(new InvestmentOperation
        {
            UserId = "u1",
            Type = InvestmentOperationType.Deposit,
            DestinationAccountId = savings.Id,
            Amount = 1000m,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await operationRepository.AddAsync(new InvestmentOperation
        {
            UserId = "u1",
            Type = InvestmentOperationType.LoanDisbursement,
            SourceAccountId = savings.Id,
            DestinationAccountId = loan.Id,
            Amount = 500m,
            Date = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        var options = Options.Create(new InvestmentsOptions { SelfLoanInterestRate = 2m });
        var service = new YearlyInterestAccrualService(
            userRepository,
            accountRepository,
            operationRepository,
            ledgerService,
            options,
            NullLogger<YearlyInterestAccrualService>.Instance);

        var first = await service.AccrueForYearAsync(2026);
        var second = await service.AccrueForYearAsync(2026);

        first.AccruedOperations.Should().Be(1);
        first.TotalAccruedAmount.Should().Be(10m);

        second.AccruedOperations.Should().Be(0);

        var operations = await dbContext.Operations
            .AsNoTracking()
            .Where(item => item.UserId == "u1")
            .OrderBy(item => item.Id)
            .ToListAsync();

        operations.Should().ContainSingle(item =>
            item.Type == InvestmentOperationType.LoanInterestAccrual &&
            item.InterestYear == 2026 &&
            item.DestinationAccountId == loan.Id &&
            item.Amount == 10m);
    }

    private static InvestmentsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new InvestmentsDbContext(options);
    }
}
