using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WaAccount.Degiro.Database;
using WaAccount.Investments.Database;
using WaAccount.Mortgage.Database;

namespace WaAccount.LocalSeed;

/// <summary>
/// Drops each module schema (tables and migration history) and migrates it again from scratch.
/// </summary>
public static class DatabaseReset
{
    public static async Task ResetAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        DbContext[] contexts =
        [
            scope.ServiceProvider.GetRequiredService<DegiroDbContext>(),
            scope.ServiceProvider.GetRequiredService<InvestmentsDbContext>(),
            scope.ServiceProvider.GetRequiredService<MortgageDbContext>()
        ];

        foreach (var context in contexts)
        {
            var schema = context.Model.GetDefaultSchema() ?? throw new InvalidOperationException($"{context.GetType().Name} has no default schema.");
            if (await context.Database.CanConnectAsync(cancellationToken))
            {
                var dropSchema = $"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE";
                await context.Database.ExecuteSqlRawAsync(dropSchema, cancellationToken);
            }

            await context.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Schema '{Schema}' reset and migrated.", schema);
        }
    }
}
