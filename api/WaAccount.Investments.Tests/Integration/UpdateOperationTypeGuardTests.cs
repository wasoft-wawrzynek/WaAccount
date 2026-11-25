using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;
using OperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Tests.Integration;

public class UpdateOperationTypeGuardTests
{
    [Fact]
    public async Task UpdateTransfer_WhenOperationIsInterestAccrual_ThrowsAndLeavesItUnchanged()
    {
        await using var dbContext = new InvestmentsDbContext(new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);
        var accountRepository = new AccountRepository(dbContext);
        var operationRepository = new OperationRepository(dbContext);

        await new UserRepository(dbContext).AddAsync("u1", "User One", "github");
        var savings = await accountRepository.AddAsync(CreateAccount("Savings", AccountType.CapitalProtected));
        var loan = await accountRepository.AddAsync(CreateAccount("Loan", AccountType.Loan));

        var accrual = await operationRepository.AddAsync(new Operation
        {
            UserId = "u1",
            Type = OperationType.LoanInterestAccrual,
            Date = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow,
            InternalOperationEntries = [new InternalOperationEntry { AccountId = loan.Id, Amount = 10m }],
            ExternalOperationEntries = [],
        });

        var handler = new UpdateTransferCommandHandler(
            accountRepository,
            operationRepository,
            new InvestmentsLedgerService(operationRepository, accountRepository),
            NullLogger<UpdateTransferCommandHandler>.Instance);

        var action = () => handler.Handle(
            new UpdateTransferCommand(accrual.Id, "u1", new TransferOperationRequest
            {
                Amount = 5m,
                Date = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                SourceAccountId = loan.Id,
                DestinationAccountId = savings.Id,
            }),
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>().WithMessage("*cannot be updated as Transfer*");

        var stored = await dbContext.Operations.AsNoTracking().SingleAsync(item => item.Id == accrual.Id);
        stored.Type.Should().Be(OperationType.LoanInterestAccrual);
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
}
