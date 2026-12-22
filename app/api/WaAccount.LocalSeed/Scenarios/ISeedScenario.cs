using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WaAccount.LocalSeed.Scenarios;

/// <summary>
/// A named data set loaded into freshly migrated module schemas.
/// </summary>
public interface ISeedScenario
{
    string Name { get; }

    /// <summary>
    /// Loads the scenario's data; the schemas are already empty and migrated.
    /// </summary>
    Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken);
}

public static class SeedScenarioExtensions
{
    public static IServiceCollection AddSeedScenarios(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ISeedScenario, EmptyScenario>();
        services.AddSingleton<ISeedScenario, DefaultScenario>();
        return services;
    }
}
