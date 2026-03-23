namespace WaAccount.Mortgage.Snapshots;

public class InterestRateChangeSnapshot
{
    public int? Id { get; init; }
    public decimal NewWiborRate { get; init; }
    public DateTime EffectiveDate { get; init; }
    public DateTime CreatedAt { get; init; }
}