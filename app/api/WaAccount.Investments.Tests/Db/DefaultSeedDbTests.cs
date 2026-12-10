using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Investments.Database;
using WaAccount.Investments.Queries;
using WaAccount.LocalSeed.Seeders;
using WaAccount.TestSupport;

namespace WaAccount.Investments.Tests.Db;

[Trait("Category", "Db")]
public class DefaultSeedDbTests(PostgresDatabaseFixture database) : IClassFixture<PostgresDatabaseFixture>
{
    [SkippableFact]
    public async Task Migrations_build_an_empty_schema_whose_seeded_ledger_queries_back_the_expected_balances()
    {
        Skip.If(database.SkipReason is not null, database.SkipReason);

        await database.ResetAsync();
        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<InvestmentsDbContext>();
            (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
            (await context.Accounts.CountAsync()).Should().Be(0);
            (await context.Operations.CountAsync()).Should().Be(0);
        }

        await database.SeedAsync("default");

        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<InvestmentsDbContext>();
            (await context.Users.CountAsync()).Should().Be(1);
            (await context.Operations.CountAsync()).Should().Be(7);

            var accounts = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new GetAccountsQuery(SeedUser.Id, IncludeArchived: true));
            accounts.Select(account => (account.CurrencyCode, account.Balance)).Should().BeEquivalentTo(new[]
            {
                ("PLN", 13000m),
                ("PLN", 21300m),
                ("EUR", 4650m),
                ("PLN", 10000m)
            });
        }
    }
}
