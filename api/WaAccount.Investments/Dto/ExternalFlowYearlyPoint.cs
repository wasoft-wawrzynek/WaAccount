namespace WaAccount.Investments.Dto;

public class ExternalFlowYearlyPoint
{
    public int Year { get; set; }

    public decimal Deposited { get; set; }

    public decimal NetFlow { get; set; }
}
