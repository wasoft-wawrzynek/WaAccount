namespace WaAccount.Mortgage.Dto;

public class Overpayment
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal AccruedInterest { get; set; }
    public decimal PrincipalReduction { get; set; }
    public DateTime CreatedAt { get; set; }
}
