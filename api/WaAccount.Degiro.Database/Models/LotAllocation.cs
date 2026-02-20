namespace WaAccount.Degiro.Database.Models;

public class LotAllocation
{
    public int Id { get; set; }
    
    public int SellTransactionId { get; set; } // Reference to the sell transaction
    
    public int PurchaseLotId { get; set; } // Which purchase lot this allocation came from
    
    public decimal QuantitySold { get; set; } // How many units from this lot were sold in this sale
    
    public decimal SalePrice { get; set; } // Price per unit at sale (for gain/loss calculation)

    public string CurrencyCode { get; set; } = null!; // Currency the product was sold in

    public DateTime SaleDate { get; set; } // When the sale occurred
    
    // Foreign keys to ExchangeRate for conversions (tracks rate date and publish date)
    public int? SaleExchangeRateId { get; set; } // Exchange rate used for sale price conversion
    public int? CostBasisExchangeRateId { get; set; } // Exchange rate used for cost basis conversion
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public Transaction SellTransaction { get; set; } = null!;
    public PurchaseLot PurchaseLot { get; set; } = null!;
    public ExchangeRate? SaleExchangeRate { get; set; }
    public ExchangeRate? CostBasisExchangeRate { get; set; }
    
    // Computed property for gain/loss per unit (original currency)
    public decimal? GainLossPerUnit => SalePrice - PurchaseLot.PricePerUnit;
    
    // Computed property for total gain/loss (original currency)
    public decimal? TotalGainLoss => GainLossPerUnit * QuantitySold;
}
