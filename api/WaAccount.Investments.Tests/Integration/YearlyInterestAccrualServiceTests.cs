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
        var loanRepository = new LoanRepository(dbContext);
        var operationRepository = new InvestmentOperationRepository(dbContext);
        var ledgerService = new InvestmentsLedgerService(operationRepository);

        await userRepository.AddAsync("u1", "User One", "github");

        var loan = await loanRepository.AddAsync(new Loan
        {
            UserId = "u1",
            Name = "Emergency Loan",
            Purpose = "Unexpected expense",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await operationRepository.AddAsync(new InvestmentOperation
        {
            UserId = "u1",
            Type = InvestmentOperationType.Deposit,
            Amount = 1000m,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await operationRepository.AddAsync(new InvestmentOperation
        {
            UserId = "u1",
            LoanId = loan.Id,
            Type = InvestmentOperationType.LoanDisbursement,
            Amount = 500m,
            Date = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        var options = Options.Create(new InvestmentsOptions { SelfLoanInterestRate = 2m });
        var service = new YearlyInterestAccrualService(
            userRepository,
            loanRepository,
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

        operations.Should().ContainSingle(item => item.Type == InvestmentOperationType.LoanInterestAccrual && item.InterestYear == 2026 && item.Amount == 10m);
    }

    private static InvestmentsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new InvestmentsDbContext(options);
    }
}
