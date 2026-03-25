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
    public DbSet<ScenarioDisbursement> ScenarioDisbursements { get; set; } = null!;
    public DbSet<ScenarioOverpayment> ScenarioOverpayments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Disbursement>()
            .ToTable("Disbursement");

        modelBuilder.Entity<Scenario>()
            .ToTable("Scenario");

        modelBuilder.Entity<Scenario>()
            .HasIndex(s => new { s.MortgageId, s.IsMain })
            .HasDatabaseName("IX_Scenario_MainPerMortgage")
            .HasFilter("\"IsMain\" = TRUE")
            .IsUnique();

        modelBuilder.Entity<Installment>()
            .ToTable("Installment");

        modelBuilder.Entity<Models.Mortgage>()
            .HasIndex(m => m.UserId)
            .HasDatabaseName("IX_Mortgages_UserId");

        modelBuilder.Entity<Scenario>()
            .HasMany(s => s.Disbursements)
            .WithMany(d => d.Scenarios)
            .UsingEntity<ScenarioDisbursement>(
                j => j.HasOne(sd => sd.Disbursement).WithMany().HasForeignKey(sd => sd.DisbursementId),
                j => j.HasOne(sd => sd.Scenario).WithMany().HasForeignKey(sd => sd.ScenarioId),
                j => j.HasKey(sd => new { sd.ScenarioId, sd.DisbursementId }));

        modelBuilder.Entity<Scenario>()
            .HasMany(s => s.Overpayments)
            .WithMany(o => o.Scenarios)
            .UsingEntity<ScenarioOverpayment>(
                j => j.HasOne(so => so.Overpayment).WithMany().HasForeignKey(so => so.OverpaymentId),
                j => j.HasOne(so => so.Scenario).WithMany().HasForeignKey(so => so.ScenarioId),
                j => j.HasKey(so => new { so.ScenarioId, so.OverpaymentId }));
    }
}
