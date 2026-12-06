using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Mortgage.Database;
using WaAccount.TestSupport;

namespace WaAccount.Mortgage.Tests.Db;

[Trait("Category", "Db")]
public class DefaultSeedDbTests(PostgresDatabaseFixture database) : IClassFixture<PostgresDatabaseFixture>
{
    [SkippableFact]
    public async Task Migrations_build_an_empty_schema_that_stores_the_seeded_mortgage_projection()
    {
        Skip.If(database.SkipReason is not null, database.SkipReason);

        await database.ResetAsync();
        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MortgageDbContext>();
            (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
            (await context.Mortgages.CountAsync()).Should().Be(0);
        }

        await database.SeedAsync("default");

        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MortgageDbContext>();
            (await context.Users.CountAsync()).Should().Be(1);
            (await context.Mortgages.CountAsync()).Should().Be(1);

            var installmentsPerScenario = await context.Installments.GroupBy(installment => installment.ScenarioId).Select(group => group.Count()).ToListAsync();
            installmentsPerScenario.Should().Equal(300, 300);
        }
    }
}
