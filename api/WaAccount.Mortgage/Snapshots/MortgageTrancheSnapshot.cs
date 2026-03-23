namespace WaAccount.Mortgage.Snapshots;

public class MortgageTrancheSnapshot
{
    public int Id { get; init; }
    public decimal Amount { get; init; }
    public DateTime? DisbursementDate { get; set; }
    public DateTime CreatedAt { get; init; }
}