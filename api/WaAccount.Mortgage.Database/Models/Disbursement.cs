namespace WaAccount.Mortgage.Database.Models;

public class Disbursement
{
    public int Id { get; set; }
    public int MortgageId { get; set; }
    public decimal Amount { get; set; }
    public DateTime? DisbursementDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Mortgage Mortgage { get; set; } = null!;
    public ICollection<Scenario> Scenarios { get; set; } = new List<Scenario>();
}
