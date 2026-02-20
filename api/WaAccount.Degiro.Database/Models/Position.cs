namespace WaAccount.Degiro.Database.Models;

public class Position
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public int ProductId { get; set; }
    
    public decimal Quantity { get; set; } // Number of units held
    
    public decimal AverageCostPrice { get; set; } // Average price paid per unit
    
    public string CurrencyCode { get; set; } = null!; // Currency in which the product is traded

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public User User { get; set; } = null!;
    public FinancialProduct Product { get; set; } = null!;
}
