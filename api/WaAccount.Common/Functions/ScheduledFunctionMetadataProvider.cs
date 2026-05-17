using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;

namespace WaAccount.Common.Functions;

public class ScheduledFunctionMetadataProvider(IServiceProvider serviceProvider, IOptions<ScheduledFunctionsOptions> options) : IFunctionMetadataProvider
{
    public async Task<ImmutableArray<IFunctionMetadata>> GetFunctionMetadataAsync(string directory)
    {
        var providers = serviceProvider
            .GetServices<IFunctionMetadataProvider>()
            .Where(p => p.GetType() != typeof(ScheduledFunctionMetadataProvider))
            .ToList();

        if (providers.Count == 0)
        {
            throw new InvalidOperationException("Default function metadata provider is not registered.");
        }

        var metadataResults = await Task.WhenAll(providers.Select(provider => provider.GetFunctionMetadataAsync(directory)));
        var metadata = metadataResults
            .SelectMany(result => result)
            .ToImmutableArray();

        // Collect all function names to exclude
        var excludedFunctionNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Exclude scheduled (TimerTrigger) functions if not enabled
        if (!options.Value.UseScheduled)
        {
            var timerFunctionNames = ResolveFunctionNamesByTriggerType(metadata, directory, "TimerTrigger");
            foreach (var name in timerFunctionNames)
            {
                excludedFunctionNames.Add(name);
            }
        }

        // Exclude HTTP-triggered functions if requested
        if (!options.Value.UseHttp)
        {
            var httpFunctionNames = ResolveFunctionNamesByTriggerType(metadata, directory, "HttpTrigger");
            foreach (var name in httpFunctionNames)
            {
                excludedFunctionNames.Add(name);
            }
        }

        // Return metadata excluding functions by trigger type
        if (excludedFunctionNames.Count == 0)
        {
            return metadata;
        }

        return metadata
            .Where(m => string.IsNullOrWhiteSpace(m.Name) || !excludedFunctionNames.Contains(m.Name))
            .ToImmutableArray();
    }

    private static HashSet<string> ResolveFunctionNamesByTriggerType(ImmutableArray<IFunctionMetadata> metadata, string directory, string triggerTypeName)
    {
        var functionNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Get all assemblies that contain function types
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
                    .Where(m => HasTriggerParameterType(m, triggerTypeName))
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

    private static bool HasTriggerParameterType(MethodInfo method, string triggerTypeName)
    {
        // Map trigger names to their parameter types
        var triggerParameterTypes = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "TimerTrigger", new[] { "TimerInfo" } },
                { "HttpTrigger", new[] { "HttpRequest" } }
            };

        if (!triggerParameterTypes.TryGetValue(triggerTypeName, out var parameterTypeNames))
        {
            return false;
        }

        return method.GetParameters()
            .Any(p => parameterTypeNames.Contains(p.ParameterType.Name));
    }
}
