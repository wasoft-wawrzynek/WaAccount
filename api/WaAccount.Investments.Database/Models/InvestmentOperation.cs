namespace WaAccount.Investments.Database.Models;

public class InvestmentOperation
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public int? SourceAccountId { get; set; }

    public int? DestinationAccountId { get; set; }

    public InvestmentOperationType Type { get; set; }

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public DateTime Date { get; set; }

    public int? InterestYear { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;

    public InvestmentAccount? SourceAccount { get; set; }

    public InvestmentAccount? DestinationAccount { get; set; }
}
