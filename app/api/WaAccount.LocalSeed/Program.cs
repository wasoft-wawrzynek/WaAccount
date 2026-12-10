using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using WaAccount.Common.ExternalServices;
using WaAccount.Degiro.Extensions;
using WaAccount.Investments.Extensions;
using WaAccount.LocalSeed;
using WaAccount.LocalSeed.Scenarios;
using WaAccount.Mortgage.Extensions;

if (!SeedCommandLine.TryParse(args, out var commandLine, out var error))
{
    Console.Error.WriteLine(error);
    Console.Error.WriteLine(SeedCommandLine.Usage);
    return 2;
}

var configuration = SeedConfiguration.Build();

var services = new ServiceCollection();
services.AddLogging(logging => logging
    .AddSimpleConsole(console => console.SingleLine = true)
    .SetMinimumLevel(LogLevel.Information)
    .AddFilter("Microsoft", LogLevel.Warning)
    .AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None)
    .AddFilter("WaAccount", LogLevel.Warning)
    .AddFilter("WaAccount.LocalSeed", LogLevel.Information));
services.AddSingleton(configuration);
services.AddSingleton(_ => LocalDirectory.Resolve());
services
    .AddDegiro(configuration)
    .AddInvestments(configuration)
    .AddMortgage(configuration);
services.AddSeedScenarios();

await using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILogger<Program>>();

var scenario = provider.GetServices<ISeedScenario>().SingleOrDefault(s => s.Name == commandLine.Scenario);
if (scenario is null)
{
    Console.Error.WriteLine($"Unknown scenario '{commandLine.Scenario}'.");
    Console.Error.WriteLine(SeedCommandLine.Usage);
    return 2;
}

if (!ConnectionGuard.IsAllowed(configuration, commandLine.AllowRemote, logger, out var refusal))
{
    Console.Error.WriteLine(refusal);
    return 3;
}

try
{
    await DatabaseReset.ResetAsync(provider, logger);
    await scenario.SeedAsync(provider, CancellationToken.None);

    logger.LogInformation("Scenario '{Scenario}' seeded.", scenario.Name);
    return 0;
}
catch (NpgsqlException ex)
{
    logger.LogError("Cannot reach Postgres: {Message} Is the local stack running (app/local-stack/dev-up.ps1)?", ex.Message);
    return 1;
}
catch (Exception ex)
{
    logger.LogError(ex, "Seeding failed: {Message}", ex.Message);
    return 1;
}
