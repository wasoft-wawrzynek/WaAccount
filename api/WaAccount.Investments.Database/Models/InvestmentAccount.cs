namespace WaAccount.Investments.Database.Models;

public class InvestmentAccount
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Purpose { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = null!;

    public InvestmentAccountKind Kind { get; set; }

    public InvestmentAccountLiquidity Liquidity { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;

    public ICollection<InvestmentOperation> SourceOperations { get; set; } = new List<InvestmentOperation>();

    public ICollection<InvestmentOperation> DestinationOperations { get; set; } = new List<InvestmentOperation>();
}
