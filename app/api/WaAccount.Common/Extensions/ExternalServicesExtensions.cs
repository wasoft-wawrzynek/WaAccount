using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WaAccount.Common.ExternalServices;

namespace WaAccount.Common.Extensions;

public static class ExternalServicesExtensions
{
    /// <summary>
    /// Registers the local folder that fakes write to and read fixtures from; resolved on first use, so real-mode hosts never touch it.
    /// </summary>
    public static IServiceCollection AddLocalDirectory(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => LocalDirectory.Resolve());
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
