namespace WaAccount.Investments.Dto;

public class OperationItem
{
    public int Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public int? LoanId { get; set; }

    public string? LoanName { get; set; }

    public int? InterestYear { get; set; }

    public string? Notes { get; set; }

    public decimal MainBalanceAfter { get; set; }

    public decimal? LoanBalanceAfter { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
