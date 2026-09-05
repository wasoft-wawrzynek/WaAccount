using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WaAccount.Investments.Database;

public class InvestmentsDbContextFactory : IDesignTimeDbContextFactory<InvestmentsDbContext>
{
    public InvestmentsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InvestmentsDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("Investments__ConnectionString");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Database=WaAccount.Investments;Username=postgres;******";
        }

        optionsBuilder.UseNpgsql(connectionString);

        return new InvestmentsDbContext(optionsBuilder.Options);
    }
}
