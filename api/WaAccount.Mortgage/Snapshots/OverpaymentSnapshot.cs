namespace WaAccount.Mortgage.Snapshots;

public class OverpaymentSnapshot
{
    public int? Id { get; init; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal AccruedInterest { get; set; }
    public decimal PrincipalReduction { get; set; }
    public DateTime CreatedAt { get; init; }
}