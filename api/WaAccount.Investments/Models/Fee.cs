namespace WaAccount.Investments.Models;

public class Fee : ITransaction
{
    public DateTime Timestamp { get; set; }
    public string Description { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; }

    public string? ProductName { get; set; }
    public string? ProductIsin { get; set; }
}
