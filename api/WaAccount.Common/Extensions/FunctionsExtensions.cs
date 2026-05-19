using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Functions;

namespace WaAccount.Common.Extensions;

public static class FunctionsExtensions
{
    /// <summary>
    /// Filters out HTTP-triggered functions from the function metadata, allowing only scheduled functions to be registered in the Azure Functions host.
    /// </summary>
    /// <param name="builder">The host application builder.</param>
    /// <param name="useHttp">If false, excludes HTTP-triggered functions from the function metadata.</param>
    public static IFunctionsWorkerApplicationBuilder DisableHttpFunctions(this IFunctionsWorkerApplicationBuilder builder)
    {
        builder.Services.AddSingleton<IFunctionMetadataProvider, ScheduledFunctionsFilter>();
        return builder;
    }
}
