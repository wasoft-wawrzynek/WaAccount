using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database;

public class InvestmentsDbContext : DbContext
{
    private const string SchemaName = "investments";

    public InvestmentsDbContext(DbContextOptions<InvestmentsDbContext> options)
        : base(options)
    {
    }

    public DbSet<RetirementAccount> RetirementAccounts { get; set; } = null!;
    public DbSet<RetirementTransaction> RetirementTransactions { get; set; } = null!;
    public DbSet<SelfLoan> SelfLoans { get; set; } = null!;
    public DbSet<SelfLoanTransaction> SelfLoanTransactions { get; set; } = null!;
    public DbSet<AccountAccess> AccountAccesses { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<RetirementAccount>()
            .ToTable("RetirementAccounts")
            .HasKey(a => a.Id);

        modelBuilder.Entity<RetirementAccount>()
            .HasIndex(a => a.UserId)
            .HasDatabaseName("IX_RetirementAccounts_UserId");

        modelBuilder.Entity<RetirementAccount>()
            .Property(a => a.AccountType)
            .HasConversion<string>();

        modelBuilder.Entity<RetirementAccount>()
            .Property(a => a.LiquidityType)
            .HasConversion<string>();

        modelBuilder.Entity<RetirementAccount>()
            .HasMany(a => a.Transactions)
            .WithOne(t => t.Account)
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RetirementAccount>()
            .HasMany(a => a.IncomingTransfers)
            .WithOne(t => t.TargetAccount)
            .HasForeignKey(t => t.TargetAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RetirementTransaction>()
            .ToTable("RetirementTransactions")
            .HasKey(t => t.Id);

        modelBuilder.Entity<RetirementTransaction>()
            .HasIndex(t => t.UserId)
            .HasDatabaseName("IX_RetirementTransactions_UserId");

        modelBuilder.Entity<RetirementTransaction>()
            .HasIndex(t => t.AccountId)
            .HasDatabaseName("IX_RetirementTransactions_AccountId");

        modelBuilder.Entity<RetirementTransaction>()
            .HasIndex(t => t.TargetAccountId)
            .HasDatabaseName("IX_RetirementTransactions_TargetAccountId");

        modelBuilder.Entity<RetirementTransaction>()
            .HasIndex(t => t.SelfLoanId)
            .HasDatabaseName("IX_RetirementTransactions_SelfLoanId");

        modelBuilder.Entity<RetirementTransaction>()
            .Property(t => t.TransactionType)
            .HasConversion<string>();

        modelBuilder.Entity<RetirementTransaction>()
            .HasOne(t => t.SelfLoan)
            .WithMany()
            .HasForeignKey(t => t.SelfLoanId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);

        modelBuilder.Entity<SelfLoan>()
            .ToTable("SelfLoans")
            .HasKey(l => l.Id);

        modelBuilder.Entity<SelfLoan>()
            .HasIndex(l => l.UserId)
            .HasDatabaseName("IX_SelfLoans_UserId");

        modelBuilder.Entity<SelfLoan>()
            .HasMany(l => l.Transactions)
            .WithOne(t => t.SelfLoan)
            .HasForeignKey(t => t.SelfLoanId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SelfLoanTransaction>()
            .ToTable("SelfLoanTransactions")
            .HasKey(t => t.Id);

        modelBuilder.Entity<SelfLoanTransaction>()
            .HasIndex(t => t.SelfLoanId)
            .HasDatabaseName("IX_SelfLoanTransactions_SelfLoanId");

        modelBuilder.Entity<AccountAccess>()
            .ToTable("AccountAccesses")
            .HasKey(a => a.Id);

        modelBuilder.Entity<AccountAccess>()
            .HasIndex(a => a.AccountId)
            .HasDatabaseName("IX_AccountAccesses_AccountId");

        modelBuilder.Entity<AccountAccess>()
            .HasIndex(a => new { a.AccountId, a.SharedWithUserId })
            .IsUnique()
            .HasDatabaseName("IX_AccountAccesses_AccountId_UserId");

        modelBuilder.Entity<AccountAccess>()
            .HasOne(a => a.Account)
            .WithMany()
            .HasForeignKey(a => a.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
