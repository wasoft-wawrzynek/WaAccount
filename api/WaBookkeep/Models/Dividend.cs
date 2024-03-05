namespace WaBookkeep.Models;

public class Dividend : ITransaction
{
    public DateTime Timestamp { get; set; }
    public string Currency { get; set; }
    public decimal Amount { get; set; }

    public Product Product { get; set; }
}
