namespace WaAccount.Investments.Dto;

public class UpdateOperationRequest
{
    public string Type { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public decimal? DestinationAmount { get; set; }

    public DateTime Date { get; set; }

    public decimal? CurrentAccountValue { get; set; }

    public int? SourceAccountId { get; set; }

    public int? DestinationAccountId { get; set; }

    public int? InterestYear { get; set; }

    public string? Notes { get; set; }
}
