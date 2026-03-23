namespace WaAccount.Mortgage.Dto;

public class InterestRateChange
{
    public int Id { get; set; }
    public decimal NewWiborRate { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime CreatedAt { get; set; }
}
