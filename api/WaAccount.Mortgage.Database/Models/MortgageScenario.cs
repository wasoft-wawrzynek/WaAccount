namespace WaAccount.Mortgage.Database.Models;

public class MortgageScenario
{
    public int Id { get; set; }
    public int MortgageId { get; set; }
    public string Name { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Mortgage Mortgage { get; set; } = null!;
    public ICollection<MortgageScenarioDisbursement> Disbursements { get; set; } = new List<MortgageScenarioDisbursement>();
    public ICollection<MortgageScenarioOverpayment> Overpayments { get; set; } = new List<MortgageScenarioOverpayment>();
}
