namespace WaAccount.Investments.Database.Models;

public enum AccountType
{
    Savings,
    Bonds,
    Fund,
    ETF,
    Crypto,
    Currency,
    Other
}

public enum LiquidityType
{
    Immediate,
    Short,
    Locked
}

public class RetirementAccount
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Currency { get; set; } = "PLN";
    public AccountType AccountType { get; set; }
    public LiquidityType LiquidityType { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RetirementTransaction> Transactions { get; set; } = new List<RetirementTransaction>();
    public ICollection<RetirementTransaction> IncomingTransfers { get; set; } = new List<RetirementTransaction>();
}
