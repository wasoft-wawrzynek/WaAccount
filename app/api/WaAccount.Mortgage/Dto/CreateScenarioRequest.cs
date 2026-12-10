namespace WaAccount.Mortgage.Dto;

public class CreateScenarioRequest
{
    public string Name { get; set; } = null!;
    public List<int> DisbursementIds { get; set; } = [];
    public List<int> OverpaymentIds { get; set; } = [];
}
