namespace WaAccount.Investments.Database.Models;

/// <summary>
/// Describes how a retirement account accumulates value — not the specific instrument.
/// </summary>
public enum AccountType
{
    /// <summary>
    /// Accounts that only earn interest or fixed-income proceeds (savings accounts, bonds).
    /// They never lose nominal value; the only growth action is recording interest credit.
    /// </summary>
    InterestBearing,

    /// <summary>
    /// Accounts whose market value changes continuously — gains and losses (funds, ETFs, crypto, currencies).
    /// Require periodic portfolio value snapshots.
    /// </summary>
    MarketValue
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
