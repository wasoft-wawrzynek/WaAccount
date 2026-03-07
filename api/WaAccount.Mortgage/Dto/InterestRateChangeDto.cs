namespace WaAccount.Mortgage.Dto;

public class InterestRateChangeDto
{
    public int Id { get; set; }
    public decimal NewWiborRate { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AddInterestRateChangeRequest
{
    public decimal NewWiborRate { get; set; }
    public DateTime EffectiveDate { get; set; }
}
