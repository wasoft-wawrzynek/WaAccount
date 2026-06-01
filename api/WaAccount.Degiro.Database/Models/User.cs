namespace WaAccount.Degiro.Database.Models;

public class User
{
    public string Id { get; set; } = null!;
    
    public string DisplayName { get; set; } = null!;
    
    public string IdentityProvider { get; set; } = null!;

    // Navigation properties
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Position> Positions { get; set; } = new List<Position>();
    public ICollection<PurchaseLot> PurchaseLots { get; set; } = new List<PurchaseLot>();
}
