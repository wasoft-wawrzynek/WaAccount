namespace WaAccount.Investments.Database.Models;

/// <summary>
/// Grants a non-owner user read-only access to a retirement account.
/// </summary>
public class AccountAccess
{
    public int Id { get; set; }

    /// <summary>The account being shared.</summary>
    public int AccountId { get; set; }

    /// <summary>The owner who granted access.</summary>
    public string OwnerUserId { get; set; } = null!;

    /// <summary>The user receiving read-only access.</summary>
    public string SharedWithUserId { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public RetirementAccount Account { get; set; } = null!;
}
