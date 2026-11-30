using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Tests.Integration;

public class UpdateLoanCommandTests
{
    [Fact]
    public async Task Handle_RenamesLoanAndItsAccountTogether()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        int loanId;
        int accountId;

        await using (var seedContext = CreateDbContext(databaseName))
        {
            await new UserRepository(seedContext).AddAsync("u1", "User One", "github");

            var loanAccount = await new AccountRepository(seedContext).AddAsync(new Account
            {
                UserId = "u1",
                Name = "Old name",
                Description = "Old purpose",
                CurrencyCode = "PLN",
                AccountType = AccountType.Loan,
                Liquidity = Liquidity.Delayed,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            });

            var loan = await new LoanRepository(seedContext).AddAsync(new Loan
            {
                Name = loanAccount.Name,
                Description = loanAccount.Description,
                CurrencyCode = loanAccount.CurrencyCode,
                AccountId = loanAccount.Id,
                StartDate = DateTime.UtcNow,
            });

            loanId = loan.Id;
            accountId = loanAccount.Id;
        }

        await using (var commandContext = CreateDbContext(databaseName))
        {
            var handler = new UpdateLoanCommandHandler(new LoanRepository(commandContext), NullLogger<UpdateLoanCommandHandler>.Instance);

            await handler.Handle(
                new UpdateLoanCommand(loanId, "u1", new UpdateLoanRequest { Name = "New name", Purpose = "New purpose" }),
                CancellationToken.None);
        }

        await using var verifyContext = CreateDbContext(databaseName);
        var savedLoan = await verifyContext.Loans.AsNoTracking().SingleAsync(item => item.Id == loanId);
        var savedAccount = await verifyContext.Accounts.AsNoTracking().SingleAsync(item => item.Id == accountId);

        savedLoan.Name.Should().Be("New name");
        savedLoan.Description.Should().Be("New purpose");
        savedAccount.Name.Should().Be("New name");
        savedAccount.Description.Should().Be("New purpose");
    }

    private static InvestmentsDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new InvestmentsDbContext(options);
    }
}
