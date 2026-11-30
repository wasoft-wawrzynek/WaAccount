namespace WaAccount.Investments.Dto;

public class MarketValuationAdjustmentOperationRequest
{
    public decimal CurrentAccountValue { get; set; }

    public DateTime Date { get; set; }

    public int DestinationAccountId { get; set; }

    public string? Notes { get; set; }
}
