using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WaAccount.Mortgage.Database;

public class MortgageDbContextFactory : IDesignTimeDbContextFactory<MortgageDbContext>
{
    private const string SchemaName = "mortgage";

    public MortgageDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MortgageDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("Mortgage__ConnectionString");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Database=WaAccount.Mortgage;Username=postgres;Password=postgres";
        }

        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
            npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", SchemaName));

        return new MortgageDbContext(optionsBuilder.Options);
    }
}
