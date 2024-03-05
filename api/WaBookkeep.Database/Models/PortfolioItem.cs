namespace WaBookkeep.Database.Models;

public class PortfolioItem
{
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; }

    public decimal UnitValue { get; set; }
    public DateTime ExchangeDate { get; set; }

    public int Available { get; set; }

    public virtual Product Product { get; set; }
}
