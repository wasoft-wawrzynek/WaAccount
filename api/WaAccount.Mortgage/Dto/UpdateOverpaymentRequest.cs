namespace WaAccount.Mortgage.Dto;

public class UpdateOverpaymentRequest
{
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
}