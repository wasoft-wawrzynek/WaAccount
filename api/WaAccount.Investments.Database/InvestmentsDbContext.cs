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

    public DbSet<Loan> Loans { get; set; } = null!;

    public DbSet<InvestmentOperation> Operations { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(SchemaName);

        modelBuilder.Entity<User>()
            .ToTable("Users")
            .HasKey(item => item.Id);

        modelBuilder.Entity<User>()
            .HasMany(item => item.Loans)
            .WithOne(item => item.User)
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<User>()
            .HasMany(item => item.Operations)
            .WithOne(item => item.User)
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Loan>()
            .ToTable("Loans")
            .HasKey(item => item.Id);

        modelBuilder.Entity<Loan>()
            .HasIndex(item => item.UserId)
            .HasDatabaseName("IX_Loans_UserId");

        modelBuilder.Entity<Loan>()
            .Property(item => item.Name)
            .HasMaxLength(120);

        modelBuilder.Entity<Loan>()
            .Property(item => item.Purpose)
            .HasMaxLength(500);

        modelBuilder.Entity<InvestmentOperation>()
            .ToTable("InvestmentOperations", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint("CK_InvestmentOperations_Amount_Positive", "\"Amount\" > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_InvestmentOperations_Consistency",
                    "(\"Type\" IN (0, 1) AND \"LoanId\" IS NULL AND \"InterestYear\" IS NULL) OR " +
                    "(\"Type\" IN (2, 3) AND \"LoanId\" IS NOT NULL AND \"InterestYear\" IS NULL) OR " +
                    "(\"Type\" = 4 AND \"LoanId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL)");
            })
            .HasKey(item => item.Id);

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => new { item.UserId, item.Date, item.Id })
            .HasDatabaseName("IX_InvestmentOperations_User_Date_Id");

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => item.LoanId)
            .HasDatabaseName("IX_InvestmentOperations_LoanId");

        modelBuilder.Entity<InvestmentOperation>()
            .HasIndex(item => new { item.LoanId, item.InterestYear, item.Type })
            .HasDatabaseName("IX_InvestmentOperations_Loan_InterestYear_Type")
            .IsUnique()
            .HasFilter("\"Type\" = 4 AND \"LoanId\" IS NOT NULL AND \"InterestYear\" IS NOT NULL");

        modelBuilder.Entity<InvestmentOperation>()
            .HasOne(item => item.Loan)
            .WithMany(item => item.Operations)
            .HasForeignKey(item => item.LoanId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InvestmentOperation>()
            .Property(item => item.Notes)
            .HasMaxLength(500);

    }
}
