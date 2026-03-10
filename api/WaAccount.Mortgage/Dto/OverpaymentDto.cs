namespace WaAccount.Mortgage.Dto;

public class OverpaymentDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal AccruedInterest { get; set; }
    public decimal PrincipalReduction { get; set; }
    public decimal? TargetInstallmentAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AddOverpaymentRequest
{
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal? TargetInstallmentAmount { get; set; }
}
