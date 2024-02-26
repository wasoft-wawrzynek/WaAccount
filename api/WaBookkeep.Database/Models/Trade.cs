namespace WaBookkeep.Database.Models;

public class Trade : ITransaction
{
    public DateTime Timestamp { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; }

    public int Count { get; set; }

    public virtual Product Product { get; set; }
    public virtual Fee? Fee { get; set; }
}
