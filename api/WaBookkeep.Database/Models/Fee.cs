namespace WaBookkeep.Database.Models;

public class Fee : ITransaction
{
    public DateTime Timestamp { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; }
    public Product Product { get; set; }
}
