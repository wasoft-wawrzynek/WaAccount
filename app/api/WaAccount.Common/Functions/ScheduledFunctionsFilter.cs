using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;

namespace WaAccount.Common.Functions;

public class ScheduledFunctionsFilter(IServiceProvider serviceProvider) : IFunctionMetadataProvider
{
    public async Task<ImmutableArray<IFunctionMetadata>> GetFunctionMetadataAsync(string directory)
    {
        var providers = serviceProvider
            .GetServices<IFunctionMetadataProvider>()
            .Where(p => p.GetType() != typeof(ScheduledFunctionsFilter))
            .ToList();

        var metadataProvider = providers.LastOrDefault()
            ?? throw new InvalidOperationException("Default function metadata provider is not registered.");

        var metadata = await metadataProvider.GetFunctionMetadataAsync(directory);

        var httpFunctionNames = ResolveFunctionNamesByTriggerType(metadata, directory, "HttpTrigger");

        return metadata
            .Where(m => string.IsNullOrWhiteSpace(m.Name) || !httpFunctionNames.Contains(m.Name))
            .ToImmutableArray();
    }

    private static HashSet<string> ResolveFunctionNamesByTriggerType(ImmutableArray<IFunctionMetadata> metadata, string directory, string triggerTypeName)
    {
        var functionNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
              .Concat(AssemblyLoadContext.Default.Assemblies)
              .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
              .Distinct()
              .ToList();

        foreach (var assembly in assemblies)
        {
            try
            {
                var methods = assembly
                    .GetTypes()
                    .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                    .Where(m => m.GetParameters().Any(p => p.ParameterType.Name == "HttpRequest"))
                    .Select(m => m.GetCustomAttribute<FunctionAttribute>())
                    .Where(a => a != null)
                    .Select(a => a!.Name);
                foreach (var methodName in methods)
                {
                    functionNames.Add(methodName);
                }
            }
            catch
            {
                // Ignore reflection errors on individual assemblies
            }
        }

        return functionNames;
    }
}
