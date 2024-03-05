namespace WaBookkeep.Database.Models;

public class Sale
{
    public DateTime Timestamp { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; }

    public int Quantity { get; set; }

    public virtual IEnumerable<SaleItem> SaleItems { get; set; }
}
