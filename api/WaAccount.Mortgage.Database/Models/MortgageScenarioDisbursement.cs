namespace WaAccount.Mortgage.Database.Models;

public class MortgageScenarioDisbursement
{
    public int ScenarioId { get; set; }
    public int TrancheId { get; set; }

    public MortgageScenario Scenario { get; set; } = null!;
    public MortgageTranche Tranche { get; set; } = null!;
}
