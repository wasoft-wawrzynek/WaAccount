namespace WaAccount.Mortgage.Database.Models;

public class InterestRateChange
{
    public int Id { get; set; }
    public int MortgageId { get; set; }
    public decimal NewWiborRate { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Mortgage Mortgage { get; set; } = null!;
}
