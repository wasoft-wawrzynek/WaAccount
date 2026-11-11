namespace WaAccount.Investments.Dto;

public class ExternalFlowOperationItem
{
    public int Id { get; set; }

    public ExternalOperationType Type { get; set; }

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public DateTime Date { get; set; }

    public OperationAccount? SourceAccount { get; set; }

    public OperationAccount? DestinationAccount { get; set; }

    public string? Notes { get; set; }
}
