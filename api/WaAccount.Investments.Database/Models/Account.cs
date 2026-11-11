namespace WaAccount.Investments.Database.Models;

public class Account
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public AccountType AccountType { get; set; }

    public Liquidity Liquidity { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;

    public Currency Currency { get; set; } = null!;

    public ICollection<InternalOperationEntry> InternalOperationEntries { get; set; } = new List<InternalOperationEntry>();

    public Loan? Loan { get; set; }
}