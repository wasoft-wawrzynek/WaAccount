namespace WaAccount.Mortgage.Dto;

public class ScenarioSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public List<int> DisbursementIds { get; set; } = [];
    public List<int> OverpaymentIds { get; set; } = [];
}
