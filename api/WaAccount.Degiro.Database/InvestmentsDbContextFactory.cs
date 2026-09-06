using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WaAccount.Degiro.Database;

public class InvestmentsDbContextFactory : IDesignTimeDbContextFactory<DegiroDbContext>
{
    private const string SchemaName = "degiro";

    public DegiroDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<DegiroDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("Degiro__ConnectionString");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Database=WaAccount.Degiro;Username=postgres;Password=postgres";
        }

        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
            npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", SchemaName));

        return new DegiroDbContext(optionsBuilder.Options);
    }
}
