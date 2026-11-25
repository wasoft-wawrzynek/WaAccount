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

    public DbSet<Account> Accounts { get; set; } = null!;

    public DbSet<Operation> Operations { get; set; } = null!;

    public DbSet<InternalOperationEntry> InternalOperationEntries { get; set; } = null!;

    public DbSet<ExternalOperationEntry> ExternalOperationEntries { get; set; } = null!;

    public DbSet<Loan> Loans { get; set; } = null!;

    public DbSet<Currency> Currencies { get; set; } = null!;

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

        modelBuilder.Entity<Currency>()
            .ToTable("Currencies")
            .HasKey(item => item.Code);

        modelBuilder.Entity<Currency>()
            .Property(item => item.Code)
            .HasMaxLength(3);

        modelBuilder.Entity<Currency>()
            .Property(item => item.Name)
            .HasMaxLength(120);

        modelBuilder.Entity<Currency>()
            .HasData(
                new Currency { Code = "PLN", Name = "Polish Zloty" },
                new Currency { Code = "EUR", Name = "Euro" },
                new Currency { Code = "USD", Name = "US Dollar" },
                new Currency { Code = "GBP", Name = "Pound Sterling" },
                new Currency { Code = "CHF", Name = "Swiss Franc" },
                new Currency { Code = "NOK", Name = "Norwegian Krone" },
                new Currency { Code = "SEK", Name = "Swedish Krona" },
                new Currency { Code = "DKK", Name = "Danish Krone" },
                new Currency { Code = "CZK", Name = "Czech Koruna" },
                new Currency { Code = "JPY", Name = "Japanese Yen" });

        modelBuilder.Entity<Account>()
            .ToTable("Accounts", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint("CK_Accounts_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
            })
            .HasKey(item => item.Id);

        modelBuilder.Entity<Account>()
            .HasIndex(item => new { item.UserId, item.IsActive })
            .HasDatabaseName("IX_Accounts_UserId_IsActive");

        modelBuilder.Entity<Account>()
            .Property(item => item.Name)
            .HasMaxLength(120);

        modelBuilder.Entity<Account>()
            .Property(item => item.Description)
            .HasMaxLength(500);

        modelBuilder.Entity<Account>()
            .Property(item => item.CurrencyCode)
            .HasMaxLength(3);

        modelBuilder.Entity<Account>()
            .HasOne(item => item.Currency)
            .WithMany(item => item.Accounts)
            .HasForeignKey(item => item.CurrencyCode)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Account>()
            .HasMany(item => item.InternalOperationEntries)
            .WithOne(item => item.Account)
            .HasForeignKey(item => item.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Operation>()
            .ToTable("Operations")
            .HasKey(item => item.Id);

        modelBuilder.Entity<Operation>()
            .Property(item => item.Description)
            .HasMaxLength(500);

        modelBuilder.Entity<Operation>()
            .HasIndex(item => new { item.UserId, item.Date, item.Id })
            .HasDatabaseName("IX_Operations_User_Date_Id");

        modelBuilder.Entity<Operation>()
            .HasMany(item => item.InternalOperationEntries)
            .WithOne(item => item.Operation)
            .HasForeignKey(item => item.OperationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Operation>()
            .HasMany(item => item.ExternalOperationEntries)
            .WithOne(item => item.Operation)
            .HasForeignKey(item => item.OperationId)
            .OnDelete(DeleteBehavior.Cascade);

        // No "Amount <> 0" check here: a market valuation's delta is rebalanced when earlier operations change
        // and may legitimately become 0. Non-zero amounts for other operation types are enforced by the app.
        modelBuilder.Entity<InternalOperationEntry>()
            .ToTable("InternalOperationEntries")
            .HasKey(item => item.Id);

        modelBuilder.Entity<InternalOperationEntry>()
            .Property(item => item.Amount)
            .HasPrecision(19, 4);

        modelBuilder.Entity<InternalOperationEntry>()
            .HasIndex(item => item.OperationId)
            .HasDatabaseName("IX_InternalOperationEntries_OperationId");

        modelBuilder.Entity<InternalOperationEntry>()
            .HasIndex(item => item.AccountId)
            .HasDatabaseName("IX_InternalOperationEntries_AccountId");

        modelBuilder.Entity<ExternalOperationEntry>()
            .ToTable("ExternalOperationEntries", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_ExternalOperationEntries_Amount_NotZero",
                    "\"Amount\" <> 0");
                tableBuilder.HasCheckConstraint(
                    "CK_ExternalOperationEntries_CurrencyCode_Length",
                    "char_length(\"CurrencyCode\") = 3");
            })
            .HasKey(item => item.Id);

        modelBuilder.Entity<ExternalOperationEntry>()
            .Property(item => item.Amount)
            .HasPrecision(19, 4);

        modelBuilder.Entity<ExternalOperationEntry>()
            .Property(item => item.CurrencyCode)
            .HasMaxLength(3);

        modelBuilder.Entity<ExternalOperationEntry>()
            .HasIndex(item => item.OperationId)
            .HasDatabaseName("IX_ExternalOperationEntries_OperationId");

        modelBuilder.Entity<ExternalOperationEntry>()
            .HasIndex(item => item.CurrencyCode)
            .HasDatabaseName("IX_ExternalOperationEntries_CurrencyCode");

        modelBuilder.Entity<ExternalOperationEntry>()
            .HasOne(item => item.Currency)
            .WithMany(item => item.ExternalOperationEntries)
            .HasForeignKey(item => item.CurrencyCode)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Loan>()
            .ToTable("Loans", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint("CK_Loans_CurrencyCode_Length", "char_length(\"CurrencyCode\") = 3");
            })
            .HasKey(item => item.Id);

        modelBuilder.Entity<Loan>()
            .Property(item => item.Name)
            .HasMaxLength(120);

        modelBuilder.Entity<Loan>()
            .Property(item => item.Description)
            .HasMaxLength(500);

        modelBuilder.Entity<Loan>()
            .Property(item => item.CurrencyCode)
            .HasMaxLength(3);

        modelBuilder.Entity<Loan>()
            .HasIndex(item => item.AccountId)
            .HasDatabaseName("IX_Loans_AccountId")
            .IsUnique();

        modelBuilder.Entity<Loan>()
            .HasOne(item => item.Account)
            .WithOne(item => item.Loan)
            .HasForeignKey<Loan>(item => item.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Loan>()
            .HasOne(item => item.Currency)
            .WithMany(item => item.Loans)
            .HasForeignKey(item => item.CurrencyCode)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
