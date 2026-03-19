namespace WaAccount.Mortgage.Dto;

public class AddOverpaymentRequest
{
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
}
