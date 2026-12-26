namespace WaAccount.Mortgage.Dto;

public class Disbursement
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime? DisbursementDate { get; set; }
}
