using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using WaAccount.Common.ExternalServices;
using WaAccount.Degiro.Extensions;
using WaAccount.Investments.Extensions;
using WaAccount.LocalSeed;
using WaAccount.LocalSeed.Scenarios;
using WaAccount.Mortgage.Extensions;
using Xunit;

namespace WaAccount.TestSupport;

/// <summary>
/// A throwaway Postgres database for <c>Category=Db</c> tests: created on the local server named by <c>WAACCOUNT_TEST_DB</c>, wired to the three DB modules
/// with fake external services, and dropped when the test class is done. Without that variable or a reachable server, <see cref="SkipReason"/> is set
/// and the tests skip themselves (reported as not verified); with <c>WAACCOUNT_TEST_DB_REQUIRED=true</c> (CI) the fixture throws instead, so they fail.
/// </summary>
public sealed class PostgresDatabaseFixture : IAsyncLifetime
{
    public const string EnvironmentVariable = "WAACCOUNT_TEST_DB";
    public const string RequiredVariable = "WAACCOUNT_TEST_DB_REQUIRED";

    private readonly Func<string, string?> readVariable;
    private string? serverConnectionString;
    private string? databaseName;
    private string? localRoot;
    private ServiceProvider? provider;

    public PostgresDatabaseFixture() : this(Environment.GetEnvironmentVariable)
    {
    }

    private PostgresDatabaseFixture(Func<string, string?> readVariable) => this.readVariable = readVariable;

    /// <summary>
    /// For tests of the fixture itself: reads its settings through <paramref name="readVariable"/> instead of the process environment.
    /// </summary>
    public static PostgresDatabaseFixture WithVariables(Func<string, string?> readVariable) => new(readVariable);

    /// <summary>
    /// Why the Db tests cannot run here; null when the database is ready.
    /// </summary>
    public string? SkipReason { get; private set; }

    public IServiceProvider Services => provider ?? throw new InvalidOperationException($"The test database is not available: {SkipReason}");

    public async Task InitializeAsync()
    {
        var required = bool.TryParse(readVariable(RequiredVariable), out var flag) && flag;
        var configured = readVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configured))
        {
            Unavailable($"{EnvironmentVariable} is not set.", required, null);
            return;
        }

        if (!ConnectionGuard.IsLocal(configured))
        {
            throw new InvalidOperationException($"{EnvironmentVariable} must point to a local Postgres server; the Db tests create and drop databases there.");
        }

        var server = new NpgsqlConnectionStringBuilder(configured);
        var name = $"waaccount_test_{Guid.NewGuid():N}";
        try
        {
            await ExecuteOnServerAsync(configured, $"CREATE DATABASE \"{name}\"");
        }
        catch (NpgsqlException ex)
        {
            Unavailable($"Cannot reach Postgres at {server.Host}:{server.Port} ({ex.Message}). Is the local stack running (app/local-stack/dev-up.ps1)?", required, ex);
            return;
        }

        serverConnectionString = configured;
        databaseName = name;
        localRoot = Path.Combine(Path.GetTempPath(), name);
        provider = BuildServices(new NpgsqlConnectionStringBuilder(configured) { Database = name }.ConnectionString, new LocalDirectory(localRoot));
    }

    /// <summary>
    /// Skips the Db tests, or fails them when <c>WAACCOUNT_TEST_DB_REQUIRED</c> is true.
    /// </summary>
    private void Unavailable(string reason, bool required, Exception? cause)
    {
        if (required)
        {
            throw new InvalidOperationException($"{reason} {RequiredVariable} is true, so the Db tests fail instead of skipping.", cause);
        }

        SkipReason = $"{reason} The Db tests did not run (not verified).";
    }

    public async Task DisposeAsync()
    {
        if (provider is not null)
        {
            await provider.DisposeAsync();
        }

        if (serverConnectionString is not null && databaseName is not null)
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteOnServerAsync(serverConnectionString, $"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)");
        }

        if (localRoot is not null && Directory.Exists(localRoot))
        {
            Directory.Delete(localRoot, recursive: true);
        }
    }

    /// <summary>
    /// Drops every module schema and migrates it again, leaving an empty database.
    /// </summary>
    public Task ResetAsync() => DatabaseReset.ResetAsync(Services, NullLogger.Instance);

    /// <summary>
    /// Loads a LocalSeed scenario (<c>empty</c> or <c>default</c>) into the already migrated schemas.
    /// </summary>
    public Task SeedAsync(string scenarioName)
    {
        var scenario = Services.GetServices<ISeedScenario>().SingleOrDefault(s => s.Name == scenarioName) ?? throw new ArgumentException($"Unknown seed scenario '{scenarioName}'.", nameof(scenarioName));
        return scenario.SeedAsync(Services, CancellationToken.None);
    }

    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    private static ServiceProvider BuildServices(string connectionString, LocalDirectory localDirectory)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Degiro:ConnectionString"] = connectionString,
                ["Investments:ConnectionString"] = connectionString,
                ["Mortgage:ConnectionString"] = connectionString,
                ["Invoices:SpreadsheetId"] = SeedConfiguration.DefaultSpreadsheetId,
                ["ExternalServices:Google:UseFake"] = "true",
                ["ExternalServices:Email:UseFake"] = "true",
                ["ExternalServices:Nbp:UseFake"] = "true"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Warning).AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None));
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(localDirectory);
        services
            .AddDegiro(configuration)
            .AddInvestments(configuration)
            .AddMortgage(configuration);
        services.AddSeedScenarios();
        return services.BuildServiceProvider();
    }

    private static async Task ExecuteOnServerAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
