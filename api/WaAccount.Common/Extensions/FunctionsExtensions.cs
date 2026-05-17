using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Functions;

namespace WaAccount.Common.Extensions;

public static class FunctionsExtensions
{
    /// <summary>
    /// Adds the scheduled functions metadata provider with optional filtering by trigger type.
    /// </summary>
    /// <param name="builder">The host application builder.</param>
    /// <param name="useScheduled">If false, excludes scheduled (TimerTrigger) functions.</param>
    /// <param name="useHttp">If true, includes HTTP-triggered functions.</param>
    public static IFunctionsWorkerApplicationBuilder ConfigureFunctions(this IFunctionsWorkerApplicationBuilder builder, bool useScheduled, bool useHttp)
    {
        builder.Services.Configure<ScheduledFunctionsOptions>(options =>
        {
            options.UseScheduled = useScheduled;
            options.UseHttp = useHttp;
        });
        builder.Services.AddSingleton<IFunctionMetadataProvider, ScheduledFunctionMetadataProvider>();
        return builder;
    }
}
