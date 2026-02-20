using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WaAccount.Degiro.Database;

public class InvestmentsDbContextFactory : IDesignTimeDbContextFactory<InvestmentsDbContext>
{
    public InvestmentsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InvestmentsDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=WaAccount.Degiro;Username=postgres;Password=postgres");

        return new InvestmentsDbContext(optionsBuilder.Options);
    }
}
