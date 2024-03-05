namespace WaBookkeep.Database.Models;

public class SaleItem
{
    public int Quantity { get; set; }

    public virtual PortfolioItem ProductLedger { get; set; }
}
