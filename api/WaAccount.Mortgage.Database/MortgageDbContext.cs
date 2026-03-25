using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database;

public class MortgageDbContext : DbContext
{
    public MortgageDbContext(DbContextOptions<MortgageDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Models.Mortgage> Mortgages { get; set; } = null!;
    public DbSet<Disbursement> Disbursements { get; set; } = null!;
    public DbSet<Scenario> Scenarios { get; set; } = null!;
    public DbSet<Installment> Installments { get; set; } = null!;
    public DbSet<InterestRateChange> InterestRateChanges { get; set; } = null!;
    public DbSet<Overpayment> Overpayments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Disbursement>()
            .ToTable("Disbursement");

        modelBuilder.Entity<Scenario>()
            .ToTable("Scenario");

        modelBuilder.Entity<Installment>()
            .ToTable("Installment");

        modelBuilder.Entity<Models.Mortgage>()
            .HasIndex(m => m.UserId)
            .HasDatabaseName("IX_Mortgages_UserId");
    }
}
