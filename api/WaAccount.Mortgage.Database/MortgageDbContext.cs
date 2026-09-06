using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database;

public class MortgageDbContext : DbContext
{
    private const string SchemaName = "mortgage";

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
        modelBuilder.HasDefaultSchema(SchemaName);

        // Configure User
        modelBuilder.Entity<User>()
            .ToTable("Users")
            .HasKey(u => u.Id);

        modelBuilder.Entity<User>()
            .HasMany(u => u.Mortgages)
            .WithMany(m => m.Users)
            .UsingEntity<Dictionary<string, object>>(
                "MortgageUsers",
                l => l.HasOne<Models.Mortgage>().WithMany().HasForeignKey("MortgageId").OnDelete(DeleteBehavior.Cascade),
                r => r.HasOne<User>().WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade),
                j =>
                {
                    j.ToTable("MortgageUsers");
                    j.HasKey("MortgageId", "UserId");
                    j.HasIndex("UserId").HasDatabaseName("IX_MortgageUsers_UserId");
                });

        // Configure Mortgage
        modelBuilder.Entity<Models.Mortgage>()
            .ToTable("Mortgages")
            .HasKey(m => m.Id);

        modelBuilder.Entity<Models.Mortgage>()
            .HasIndex(m => m.OwnerId)
            .HasDatabaseName("IX_Mortgages_OwnerId");

        modelBuilder.Entity<Models.Mortgage>()
            .HasOne(m => m.Owner)
            .WithMany()
            .HasForeignKey(m => m.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Models.Mortgage>()
            .HasMany(m => m.Disbursements)
            .WithOne(d => d.Mortgage)
            .HasForeignKey(d => d.MortgageId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Models.Mortgage>()
            .HasMany(m => m.Scenarios)
            .WithOne(s => s.Mortgage)
            .HasForeignKey(s => s.MortgageId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Models.Mortgage>()
            .HasMany(m => m.InterestRateChanges)
            .WithOne(irc => irc.Mortgage)
            .HasForeignKey(irc => irc.MortgageId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Models.Mortgage>()
            .HasMany(m => m.Overpayments)
            .WithOne(o => o.Mortgage)
            .HasForeignKey(o => o.MortgageId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure Disbursement
        modelBuilder.Entity<Disbursement>()
            .ToTable("Disbursements")
            .HasKey(d => d.Id);

        modelBuilder.Entity<Disbursement>()
            .HasIndex(d => d.MortgageId)
            .HasDatabaseName("IX_Disbursements_MortgageId");

        // Configure Scenario
        modelBuilder.Entity<Scenario>()
            .ToTable("Scenarios")
            .HasKey(s => s.Id);

        modelBuilder.Entity<Scenario>()
            .HasIndex(s => s.MortgageId)
            .HasDatabaseName("IX_Scenarios_MortgageId");

        modelBuilder.Entity<Scenario>()
            .HasIndex(s => new { s.MortgageId, s.IsMain })
            .HasDatabaseName("IX_Scenario_MainPerMortgage")
            .HasFilter("\"IsMain\" = TRUE")
            .IsUnique();

        modelBuilder.Entity<Scenario>()
            .HasMany(s => s.Entries)
            .WithOne(i => i.Scenario)
            .HasForeignKey(i => i.ScenarioId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Scenario>()
            .HasMany(s => s.Disbursements)
            .WithMany(d => d.Scenarios)
            .UsingEntity<ScenarioDisbursement>(
                l => l.HasOne(sd => sd.Disbursement).WithMany(),
                r => r.HasOne(sd => sd.Scenario).WithMany(),
                j =>
                {
                    j.HasKey(sd => new { sd.ScenarioId, sd.DisbursementId });
                    j.ToTable("ScenarioDisbursements");
                });

        modelBuilder.Entity<Scenario>()
            .HasMany(s => s.Overpayments)
            .WithMany(o => o.Scenarios)
            .UsingEntity<ScenarioOverpayment>(
                l => l.HasOne(so => so.Overpayment).WithMany(),
                r => r.HasOne(so => so.Scenario).WithMany(),
                j =>
                {
                    j.HasKey(so => new { so.ScenarioId, so.OverpaymentId });
                    j.ToTable("ScenarioOverpayments");
                });

        // Configure Installment
        modelBuilder.Entity<Installment>()
            .ToTable("Installments")
            .HasKey(i => i.Id);

        modelBuilder.Entity<Installment>()
            .HasIndex(i => i.ScenarioId)
            .HasDatabaseName("IX_Installments_ScenarioId");

        modelBuilder.Entity<Installment>()
            .HasIndex(i => new { i.ScenarioId, i.InstallmentNumber })
            .HasDatabaseName("IX_Installments_ScenarioId_InstallmentNumber");

        // Configure InterestRateChange
        modelBuilder.Entity<InterestRateChange>()
            .ToTable("InterestRateChanges")
            .HasKey(irc => irc.Id);

        modelBuilder.Entity<InterestRateChange>()
            .HasIndex(irc => irc.MortgageId)
            .HasDatabaseName("IX_InterestRateChanges_MortgageId");

        // Configure Overpayment
        modelBuilder.Entity<Overpayment>()
            .ToTable("Overpayments")
            .HasKey(o => o.Id);

        modelBuilder.Entity<Overpayment>()
            .HasIndex(o => o.MortgageId)
            .HasDatabaseName("IX_Overpayments_MortgageId");

        // Configure ScenarioDisbursement join table
        modelBuilder.Entity<ScenarioDisbursement>()
            .HasKey(sd => new { sd.ScenarioId, sd.DisbursementId });

        // Configure ScenarioOverpayment join table
        modelBuilder.Entity<ScenarioOverpayment>()
            .HasKey(so => new { so.ScenarioId, so.OverpaymentId });
    }
}
