using Microsoft.Extensions.Configuration;

namespace WaAccount.LocalSeed;

/// <summary>
/// Settings for the seeder: localhost defaults (the Docker Postgres from <c>app/local-stack/docker-compose.yml</c>), overridden by environment variables such as
/// <c>Degiro__ConnectionString</c>. External services are always fakes, whatever the environment says.
/// </summary>
public static class SeedConfiguration
{
    public const string DbPortVariable = "WAACCOUNT_DB_PORT";
    public const string DefaultSpreadsheetId = "local-time-log";

    public static readonly string[] ModuleSections = ["Degiro", "Investments", "Mortgage"];

    public static IConfiguration Build()
    {
        var port = Environment.GetEnvironmentVariable(DbPortVariable) is { Length: > 0 } configuredPort ? configuredPort : "5433";
        var localConnectionString = $"Host=localhost;Port={port};Database=waaccount;Username=postgres;Password=postgres";

        var defaults = ModuleSections.ToDictionary(section => $"{section}:ConnectionString", _ => (string?)localConnectionString);
        defaults["Invoices:SpreadsheetId"] = DefaultSpreadsheetId;

        return new ConfigurationBuilder()
            .AddInMemoryCollection(defaults)
            .AddEnvironmentVariables()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalServices:Google:UseFake"] = "true",
                ["ExternalServices:Email:UseFake"] = "true",
                ["ExternalServices:Nbp:UseFake"] = "true"
            })
            .Build();
    }
}
