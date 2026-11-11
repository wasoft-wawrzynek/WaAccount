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
        var accountRepository = new AccountRepository(dbContext);
        var loanRepository = new LoanRepository(dbContext);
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

        var loanAccount = await accountRepository.AddAsync(new Account
        {
            UserId = "u1",
            Name = "Emergency Loan",
            Description = "Unexpected expense",
            CurrencyCode = "PLN",
            AccountType = AccountType.Loan,
            Liquidity = Liquidity.Delayed,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await loanRepository.AddAsync(new Loan
        {
            Name = loanAccount.Name,
            Description = loanAccount.Description,
            CurrencyCode = loanAccount.CurrencyCode,
            AccountId = loanAccount.Id,
            StartDate = DateTime.UtcNow,
        });

        await operationRepository.AddAsync(new Operation
        {
            UserId = "u1",
            Type = OperationType.ExternalFlow,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = savings.Id,
                    Amount = 1000m,
                }
            ],
            ExternalOperationEntries =
            [
                new ExternalOperationEntry
                {
                    Amount = 1000m,
                    CurrencyCode = "PLN",
                }
            ]
        });

        await operationRepository.AddAsync(new Operation
        {
            UserId = "u1",
            Type = OperationType.Transfer,
            Date = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = savings.Id,
                    Amount = -500m,
                },
                new InternalOperationEntry
                {
                    AccountId = loanAccount.Id,
                    Amount = 500m,
                }
            ],
            ExternalOperationEntries = []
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
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .Where(item => item.UserId == "u1")
            .OrderBy(item => item.Id)
            .ToListAsync();

        operations.Should().ContainSingle(item =>
            item.Type == OperationType.LoanInterestAccrual &&
            item.Date.Year == 2026 &&
            item.InternalOperationEntries.Any(entry => entry.AccountId == loanAccount.Id && entry.Amount == 10m));
    }

    private static InvestmentsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new InvestmentsDbContext(options);
    }
}
