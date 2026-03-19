namespace WaAccount.Mortgage.Dto;

public class Tranche
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime? DisbursementDate { get; set; }
}
