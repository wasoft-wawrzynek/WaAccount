namespace WaAccount.Investments.Dto;

public class OperationItem
{
    public int Id { get; set; }

    public OperationType Type { get; set; }

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public DateTime Date { get; set; }

    public OperationAccount? SourceAccount { get; set; }

    public OperationAccount? DestinationAccount { get; set; }

    public string? Notes { get; set; }

    public decimal MainBalanceAfter { get; set; }

    public decimal? LoanBalanceAfter { get; set; }

    public decimal? DestinationAccountBalanceAfter { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
