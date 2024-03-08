namespace WaBookkeep.Database.Models;

public class Holding
{
    public Guid Id { get; set; }

    public DateTime Timestamp { get; set; }

    public decimal UnitPrice { get; set; }
    public string Currency { get; set; }

    public decimal UnitValue { get; set; }
    public DateTime ExchangeDate { get; set; }

    public int Available { get; set; }

    public virtual Product Product { get; set; }
}
