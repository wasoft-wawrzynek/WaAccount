namespace WaAccount.Investments.Dto;

public class LoanInterestAccrualOperationRequest
{
    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public int DestinationAccountId { get; set; }

    public string? Notes { get; set; }
}
