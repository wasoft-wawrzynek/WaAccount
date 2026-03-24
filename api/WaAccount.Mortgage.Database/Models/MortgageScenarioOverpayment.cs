namespace WaAccount.Mortgage.Database.Models;

public class MortgageScenarioOverpayment
{
    public int ScenarioId { get; set; }
    public int OverpaymentId { get; set; }

    public MortgageScenario Scenario { get; set; } = null!;
    public Overpayment Overpayment { get; set; } = null!;
}
