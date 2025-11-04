namespace WaAccount.Investments.Models;

public class Trade : ITransaction
{
    public DateTime Timestamp { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; }

    public int Quantity { get; set; }

    public string? Comment { get; set; }

    public string ProductName { get; set; }
    public string ProductIsin { get; set; }
}
