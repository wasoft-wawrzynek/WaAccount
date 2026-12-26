using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WaAccount.Investments.Database;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Tests.Integration;

public class OperationRepositoryTests
{
    [Fact]
    public async Task AddAsync_WhenSaveFails_DoesNotLeaveOperationQueuedForNextSave()
    {
        var failOnce = new FailFirstSaveInterceptor();
        var options = new DbContextOptionsBuilder<InvestmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .AddInterceptors(failOnce)
            .Options;

        await using var dbContext = new InvestmentsDbContext(options);
        var repository = new OperationRepository(dbContext);

        var first = CreateOperation("first");
        var failing = async () => await repository.AddAsync(first);
        await failing.Should().ThrowAsync<DbUpdateException>();
        first.InternalOperationEntries.Should().HaveCount(1, "the caller's object should be left intact");

        await repository.AddAsync(CreateOperation("second"));

        var saved = await dbContext.Operations.AsNoTracking().Select(item => item.Description).ToListAsync();
        saved.Should().Equal("second");
        (await dbContext.InternalOperationEntries.CountAsync()).Should().Be(1);
    }

    private static Operation CreateOperation(string description) => new()
    {
        UserId = "u1",
        Type = OperationType.IncomeCredit,
        Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        Description = description,
        CreatedAt = DateTime.UtcNow,
        InternalOperationEntries = [new InternalOperationEntry { AccountId = 1, Amount = 10m }],
        ExternalOperationEntries = [],
    };

    private sealed class FailFirstSaveInterceptor : SaveChangesInterceptor
    {
        private bool failed;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (!failed)
            {
                failed = true;
                throw new DbUpdateException("Simulated failure.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
