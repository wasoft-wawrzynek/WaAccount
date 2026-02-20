using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Api.Auth;

namespace WaAccount.Api.Extensions;

internal static class SetupExtensions
{
    public static IFunctionsWorkerApplicationBuilder AddAuthentication(this IFunctionsWorkerApplicationBuilder builder)
    {
        using var serviceProvider = builder.Services.BuildServiceProvider();
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var disableAuthentication = configuration.GetValue<bool>("DisableAuthentication");
        
        if (disableAuthentication)
        {
            builder.UseMiddleware<DisabledAuthenticationMiddleware>();
        }
        else
        {
            builder.UseMiddleware<SwaAuthenticationMiddleware>();
        }

        builder.Services.AddScoped<UserContext>();
        return builder;
    }
}
