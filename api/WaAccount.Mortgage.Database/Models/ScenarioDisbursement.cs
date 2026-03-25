namespace WaAccount.Mortgage.Database.Models;

public class ScenarioDisbursement
{
    public int ScenarioId { get; set; }
    public int DisbursementId { get; set; }

    public Scenario Scenario { get; set; } = null!;
    public Disbursement Disbursement { get; set; } = null!;
}
