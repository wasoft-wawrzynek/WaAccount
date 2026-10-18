namespace WaAccount.Investments.Dto;

public class UpdateOperationRequest
{
    public string Type { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public int? LoanId { get; set; }

    public int? InterestYear { get; set; }

    public string? Notes { get; set; }
}
