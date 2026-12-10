namespace WaAccount.Degiro.Database.Models;

public class PurchaseLot
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public int ProductId { get; set; }
    
    public int TransactionId { get; set; } // Reference to the buy transaction
    
    public decimal QuantityPurchased { get; set; } // Total units bought in this lot
    
    public decimal QuantityRemaining { get; set; } // Units not yet sold (= QuantityPurchased - sum of LotAllocations)
    
    public decimal PricePerUnit { get; set; } // Purchase price per unit
    
    public string CurrencyCode { get; set; } = null!; // Currency the product was purchased in

    public DateTime PurchaseDate { get; set; } // When this lot was purchased
    
    // Foreign key to ExchangeRate for conversion (tracks rate date and publish date)
    public int? ExchangeRateId { get; set; } // Exchange rate used for conversion
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public User User { get; set; } = null!;
    public FinancialProduct Product { get; set; } = null!;
    public Transaction Transaction { get; set; } = null!;
    public ExchangeRate? ExchangeRate { get; set; }
    public ICollection<LotAllocation> Allocations { get; set; } = new List<LotAllocation>();
}
