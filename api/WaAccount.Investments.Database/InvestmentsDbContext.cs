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

    public DbSet<User> Users { get; set; } = null!;

    public DbSet<InvestmentAccount> Accounts { get; set; } = null!;

    public DbSet<InvestmentOperation> Operations { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<User>()
            .ToTable("Users")
            .HasKey(item => item.Id);

        modelBuilder.Entity<User>()
            .HasMany(item => item.Accounts)
            .WithOne(item => item.User)
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<User>()
            .HasMany(item => item.Operations)
            .WithOne(item => item.User)
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvestmentAccount>()
            .ToTable("Accounts", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint("CK_Accounts_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
            })
            .HasKey(item => item.Id);

        modelBuilder.Entity<InvestmentAccount>()
            .HasIndex(item => new { item.UserId, item.IsArchived })
            .HasDatabaseName("IX_Accounts_UserId_IsArchived");

        modelBuilder.Entity<InvestmentAccount>()
            .Property(item => item.Name)
            .HasMaxLength(120);

        modelBuilder.Entity<InvestmentAccount>()
            .Property(item => item.Purpose)
            .HasMaxLength(500);

        modelBuilder.Entity<InvestmentAccount>()
            .Property(item => item.CurrencyCode)
            .HasMaxLength(3);

        modelBuilder.Entity<InvestmentAccount>()
            .HasMany(item => item.SourceOperations)
            .WithOne(item => item.SourceAccount)
            .HasForeignKey(item => item.SourceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InvestmentAccount>()
            .HasMany(item => item.DestinationOperations)
            .WithOne(item => item.DestinationAccount)
            .HasForeignKey(item => item.DestinationAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InvestmentOperation>()
            .ToTable("InvestmentOperations", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_InvestmentOperations_Amount_Positive",
                    "((\"Type\" = 6 AND \"Amount\" <> 0) OR (\"Type\" <> 6 AND \"Amount\" > 0))");
                tableBuilder.HasCheckConstraint(
                    "CK_InvestmentOperations_Consistency",
                    "(\"Type\" = 0 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND (\"DestinationAmount\" IS NULL OR \"DestinationAmount\" > 0)) OR " +
                    "(\"Type\" = 1 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR " +
                    "(\"Type\" IN (2, 3) AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR " +
                    "(\"Type\" = 4 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL AND \"DestinationAmount\" IS NULL) OR " +
                    "(\"Type\" = 5 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR " +
                    "(\"Type\" = 6 AND \"SourceAccountId\" IS NULL AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NULL AND \"DestinationAmount\" IS NULL) OR " +
                    "(\"Type\" = 7 AND \"SourceAccountId\" IS NOT NULL AND \"DestinationAccountId\" IS NOT NULL AND \"SourceAccountId\" <> \"DestinationAccountId\" AND \"InterestYear\" IS NULL AND (\"DestinationAmount\" IS NULL OR \"DestinationAmount\" > 0))");
            })
            .HasKey(item => item.Id);

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => new { item.UserId, item.Date, item.Id })
            .HasDatabaseName("IX_InvestmentOperations_User_Date_Id");

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => item.SourceAccountId)
            .HasDatabaseName("IX_InvestmentOperations_SourceAccountId");

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => item.DestinationAccountId)
            .HasDatabaseName("IX_InvestmentOperations_DestinationAccountId");

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => new { item.DestinationAccountId, item.InterestYear, item.Type })
            .HasDatabaseName("IX_InvestmentOperations_LoanInterest_Year")
            .IsUnique()
            .HasFilter("\"Type\" = 4 AND \"DestinationAccountId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL");

        modelBuilder.Entity<InvestmentOperation>()
            .Property(item => item.Notes)
            .HasMaxLength(500);

    }
}
