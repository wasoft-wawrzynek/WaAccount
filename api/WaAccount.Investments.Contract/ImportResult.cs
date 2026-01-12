namespace WaAccount.Investments.Contract;

public class ImportResult
{
    public int Purchases { get; set; }
    public int Sales { get; set; }
    public int Fees { get; set; }
    public int Dividends { get; set; }
    public int Ignored { get; set; }
}
