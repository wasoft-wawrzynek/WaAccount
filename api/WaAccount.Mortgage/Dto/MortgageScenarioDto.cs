namespace WaAccount.Mortgage.Dto;

public class MortgageScenarioDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public List<int> TrancheIds { get; set; } = [];
    public List<int> OverpaymentIds { get; set; } = [];
}

public class CreateScenarioRequest
{
    public string Name { get; set; } = null!;
    public List<int> TrancheIds { get; set; } = [];
    public List<int> OverpaymentIds { get; set; } = [];
}

public class UpdateScenarioRequest
{
    public string Name { get; set; } = null!;
    public List<int> TrancheIds { get; set; } = [];
    public List<int> OverpaymentIds { get; set; } = [];
}
