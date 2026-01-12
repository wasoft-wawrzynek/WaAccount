namespace WaAccount.Investments.Database.Models;

public class Purchase
{
    public Guid Id { get; set; }

    public DateTime Timestamp { get; set; }
    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; }

    public virtual Product Product { get; set; }
    public virtual Fee? Fee { get; set; }
}
