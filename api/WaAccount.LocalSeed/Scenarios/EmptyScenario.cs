using Microsoft.Extensions.Configuration;
using WaAccount.Common.ExternalServices;
using WaAccount.LocalSeed.Seeders;

namespace WaAccount.LocalSeed.Scenarios;

/// <summary>
/// Migrated schemas without rows and a time log with empty year tabs.
/// </summary>
public sealed class EmptyScenario(IConfiguration configuration, LocalDirectory localDirectory) : ISeedScenario
{
    public string Name => "empty";

    public Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        TimeLogFixture.WriteAsync(localDirectory, configuration["Invoices:SpreadsheetId"]!, DateOnly.FromDateTime(DateTime.Today), filled: false, cancellationToken);
}
