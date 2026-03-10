using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database;

public class MortgageDbContext : DbContext
{
    public MortgageDbContext(DbContextOptions<MortgageDbContext> options)
        : base(options)
    {
    }

    public DbSet<Models.Mortgage> Mortgages { get; set; } = null!;
    public DbSet<MortgageTranche> MortgageTranches { get; set; } = null!;
    public DbSet<ScheduleVersion> ScheduleVersions { get; set; } = null!;
    public DbSet<ScheduleEntry> ScheduleEntries { get; set; } = null!;
    public DbSet<InterestRateChange> InterestRateChanges { get; set; } = null!;
    public DbSet<Overpayment> Overpayments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Models.Mortgage>()
            .HasIndex(m => m.UserId)
            .HasDatabaseName("IX_Mortgages_UserId");

        modelBuilder.Entity<ScheduleVersion>()
            .HasOne(sv => sv.TriggerInterestRateChange)
            .WithMany()
            .HasForeignKey(sv => sv.TriggerInterestRateChangeId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ScheduleVersion>()
            .HasOne(sv => sv.TriggerOverpayment)
            .WithMany()
            .HasForeignKey(sv => sv.TriggerOverpaymentId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ScheduleVersion>()
            .HasOne(sv => sv.TriggerTrancheDisbursement)
            .WithMany()
            .HasForeignKey(sv => sv.TriggerTrancheDisbursementId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
