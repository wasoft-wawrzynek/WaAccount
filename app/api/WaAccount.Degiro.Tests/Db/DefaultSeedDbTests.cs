using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Degiro.Database;
using WaAccount.TestSupport;

namespace WaAccount.Degiro.Tests.Db;

[Trait("Category", "Db")]
public class DefaultSeedDbTests(PostgresDatabaseFixture database) : IClassFixture<PostgresDatabaseFixture>
{
    [SkippableFact]
    public async Task Migrations_build_an_empty_schema_that_takes_the_default_seed_import()
    {
        Skip.If(database.SkipReason is not null, database.SkipReason);

        await database.ResetAsync();
        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<DegiroDbContext>();
            (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
            (await context.Transactions.CountAsync()).Should().Be(0);
        }

        await database.SeedAsync("default");

        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<DegiroDbContext>();
            (await context.Users.CountAsync()).Should().Be(1);
            (await context.Transactions.CountAsync()).Should().Be(13);
            (await context.PurchaseLots.CountAsync()).Should().Be(3);
            (await context.LotAllocations.CountAsync()).Should().Be(5);
            (await context.ExchangeRates.CountAsync()).Should().Be(4);
        }
    }
}
