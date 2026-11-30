using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WaAccount.Common.Extensions;

public static class MigrationExtensions
{
    /// <summary>
    /// Runs <paramref name="migrate"/> when the <c>RunMigrations</c> setting is enabled.
    /// </summary>
    public static IServiceProvider MigrateIfEnabled(this IServiceProvider serviceProvider, Action<IServiceProvider> migrate)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        if (configuration.GetValue<bool?>("RunMigrations") ?? false)
        {
            migrate(serviceProvider);
        }

        return serviceProvider;
    }
}
