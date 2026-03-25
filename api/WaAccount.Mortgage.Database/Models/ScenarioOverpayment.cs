namespace WaAccount.Mortgage.Database.Models;

public class ScenarioOverpayment
{
    public int ScenarioId { get; set; }
    public int OverpaymentId { get; set; }

    public Scenario Scenario { get; set; } = null!;
    public Overpayment Overpayment { get; set; } = null!;
}
