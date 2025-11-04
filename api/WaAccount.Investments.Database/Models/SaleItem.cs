namespace WaAccount.Investments.Database.Models;

public class SaleItem
{
    public int Quantity { get; set; }

    public virtual Sale Sale { get; set; }
    public virtual Holding Holding { get; set; }
}
