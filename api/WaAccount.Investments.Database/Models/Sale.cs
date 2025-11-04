namespace WaAccount.Investments.Database.Models;

public class Sale
{
    public Guid Id { get; set; }
    public DateTime Timestamp { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; }

    public int Quantity { get; set; }

    public decimal ExchangeRate { get; set; }
    public decimal UnitValue { get; set; }
    public DateOnly ValueDate { get; set; }

    public virtual Product Product { get; set; }
    public virtual IList<SaleItem> SaleItems { get; set; }
}
