using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Common.Auth;
using WaAccount.Common.Middleware;

namespace WaAccount.Api.Extensions;

internal static class SetupExtensions
{
    public static IFunctionsWorkerApplicationBuilder AddAuthentication(this IFunctionsWorkerApplicationBuilder builder, IConfiguration configuration)
    {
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

    public static IFunctionsWorkerApplicationBuilder AddExceptionHandling(this IFunctionsWorkerApplicationBuilder builder)
    {
        builder.UseMiddleware<ExceptionHandlingMiddleware>();
        return builder;
    }

    public static IFunctionsWorkerApplicationBuilder AddRequestValidation(this IFunctionsWorkerApplicationBuilder builder)
    {
        builder.UseMiddleware<RequestValidationMiddleware>();
        return builder;
    }
}
