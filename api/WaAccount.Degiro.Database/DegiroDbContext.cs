using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database;

public class DegiroDbContext : DbContext
{
    private const string SchemaName = "degiro";

    public DegiroDbContext(DbContextOptions<DegiroDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<FinancialProduct> FinancialProducts { get; set; } = null!;
    public DbSet<Transaction> Transactions { get; set; } = null!;
    public DbSet<Position> Positions { get; set; } = null!;
    public DbSet<PurchaseLot> PurchaseLots { get; set; } = null!;
    public DbSet<LotAllocation> LotAllocations { get; set; } = null!;
    public DbSet<ExchangeRate> ExchangeRates { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => new { t.UserId, t.ImportKey })
            .HasDatabaseName("IX_Transactions_UserId_ImportKey")
            .IsUnique()
            .HasFilter("\"ImportKey\" IS NOT NULL");
    }
}
