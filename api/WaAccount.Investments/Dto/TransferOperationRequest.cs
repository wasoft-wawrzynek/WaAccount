namespace WaAccount.Investments.Dto;

public class TransferOperationRequest
{
    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public DateTime Date { get; set; }

    public int SourceAccountId { get; set; }

    public int DestinationAccountId { get; set; }

    public string? Notes { get; set; }
}
