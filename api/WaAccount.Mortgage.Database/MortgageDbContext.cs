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
    public DbSet<MortgageTranche> MortgageTranches { get; set; } = null!;
    public DbSet<ScheduleVersion> ScheduleVersions { get; set; } = null!;
    public DbSet<ScheduleEntry> ScheduleEntries { get; set; } = null!;
    public DbSet<InterestRateChange> InterestRateChanges { get; set; } = null!;
    public DbSet<Overpayment> Overpayments { get; set; } = null!;
    public DbSet<MortgageScenario> MortgageScenarios { get; set; } = null!;
    public DbSet<MortgageScenarioDisbursement> MortgageScenarioDisbursements { get; set; } = null!;
    public DbSet<MortgageScenarioOverpayment> MortgageScenarioOverpayments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Models.Mortgage>()
            .HasIndex(m => m.UserId)
            .HasDatabaseName("IX_Mortgages_UserId");

        modelBuilder.Entity<MortgageScenarioDisbursement>()
            .HasKey(d => new { d.ScenarioId, d.TrancheId });

        modelBuilder.Entity<MortgageScenarioOverpayment>()
            .HasKey(o => new { o.ScenarioId, o.OverpaymentId });
    }
}
