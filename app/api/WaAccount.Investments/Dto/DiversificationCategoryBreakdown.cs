namespace WaAccount.Investments.Dto;

public class DiversificationCategoryBreakdown
{
    public decimal ValuePln { get; set; }

    public decimal Share { get; set; }

    public List<DiversificationAccount> Accounts { get; set; } = [];
}
