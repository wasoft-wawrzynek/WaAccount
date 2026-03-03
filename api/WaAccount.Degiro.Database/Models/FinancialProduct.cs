namespace WaAccount.Degiro.Database.Models;

public class FinancialProduct
{
    public int Id { get; set; }
    
    public string Isin { get; set; } = null!;
    
    public string Name { get; set; } = null!;
    
    public string? Description { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Position> Positions { get; set; } = new List<Position>();
}
