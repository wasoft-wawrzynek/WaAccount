namespace WaAccount.Investments.Database.Models;

public class InvestmentOperation
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public int? LoanId { get; set; }

    public InvestmentOperationType Type { get; set; }

    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public int? InterestYear { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;

    public Loan? Loan { get; set; }
}
