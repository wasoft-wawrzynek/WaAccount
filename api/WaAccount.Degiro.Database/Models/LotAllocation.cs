namespace WaAccount.Degiro.Database.Models;

public class LotAllocation
{
    /// <summary>
    /// Primary key for the lot allocation.
    /// </summary>
    public int Id { get; set; }
    
    /// <summary>
    /// Reference to the sale transaction that consumed this purchase lot.
    /// </summary>
    public int SaleTransactionId { get; set; }
    
    /// <summary>
    /// Reference to the purchase lot the allocation was taken from.
    /// </summary>
    public int PurchaseLotId { get; set; }
    
    /// <summary>
    /// Number of units from the purchase lot that were sold in the sale transaction.
    /// </summary>
    public decimal QuantitySold { get; set; }
    
    /// <summary>
    /// Price per unit at the time of sale in the original currency.
    /// </summary>
    public decimal SalePrice { get; set; }

    /// <summary>
    /// Currency code of the sale transaction.
    /// </summary>
    public string CurrencyCode { get; set; } = null!;

    /// <summary>
    /// Date the sale transaction occurred.
    /// </summary>
    public DateTime SaleDate { get; set; }
    
    /// <summary>
    /// Exchange rate used to convert the sale price to PLN.
    /// </summary>
    public int? SaleExchangeRateId { get; set; }

    /// <summary>
    /// Exchange rate used to convert the purchase price to PLN.
    /// </summary>
    public int? PurchaseExchangeRateId { get; set; }
    
    /// <summary>
    /// UTC timestamp when the allocation record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Sale transaction associated with this allocation.
    /// </summary>
    public Transaction SaleTransaction { get; set; } = null!;

    /// <summary>
    /// Purchase lot that provided the allocated quantity.
    /// </summary>
    public PurchaseLot PurchaseLot { get; set; } = null!;

    /// <summary>
    /// Exchange rate used for sale price conversion.
    /// </summary>
    public ExchangeRate? SaleExchangeRate { get; set; }

    /// <summary>
    /// Exchange rate used for purchase price conversion.
    /// </summary>
    public ExchangeRate? PurchaseExchangeRate { get; set; }
}
