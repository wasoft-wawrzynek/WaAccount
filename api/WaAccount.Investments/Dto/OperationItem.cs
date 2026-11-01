namespace WaAccount.Investments.Dto;

public class OperationItem
{
    public int Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public DateTime Date { get; set; }

    public int? SourceAccountId { get; set; }

    public string? SourceAccountName { get; set; }

    public string? SourceAccountCurrencyCode { get; set; }

    public int? DestinationAccountId { get; set; }

    public string? DestinationAccountName { get; set; }

    public string? DestinationAccountCurrencyCode { get; set; }

    public int? InterestYear { get; set; }

    public string? Notes { get; set; }

    public decimal MainBalanceAfter { get; set; }

    public decimal? LoanBalanceAfter { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
