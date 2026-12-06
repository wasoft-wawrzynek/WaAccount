using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace WaAccount.LocalSeed;

/// <summary>
/// Refuses to drop and seed schemas on anything but a local database, unless <c>--allow-remote</c> was given (only by <c>ops/reset-test-db.ps1</c>, after its own confirmation).
/// </summary>
public static class ConnectionGuard
{
    private static readonly string[] LocalHosts = ["localhost", "127.0.0.1", "::1"];

    public static bool IsAllowed(IConfiguration configuration, bool allowRemote, ILogger logger, out string? refusal)
    {
        refusal = null;
        foreach (var section in SeedConfiguration.ModuleSections)
        {
            var connectionString = configuration[$"{section}:ConnectionString"];
            if (IsLocal(connectionString))
            {
                continue;
            }

            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            if (!allowRemote)
            {
                refusal = $"{section}:ConnectionString points to '{builder.Host}', not localhost. LocalSeed drops schemas, so it only runs against a local database.";
                return false;
            }

            logger.LogWarning("{Section}: seeding the remote database {Host}/{Database} (--allow-remote).", section, builder.Host, builder.Database);
        }

        return true;
    }

    /// <summary>
    /// True when every host in the Postgres connection string is a loopback name or address.
    /// </summary>
    public static bool IsLocal(string? connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var hosts = (builder.Host ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return hosts.Length > 0 && hosts.All(host => LocalHosts.Contains(host, StringComparer.OrdinalIgnoreCase));
    }
}
