namespace WaAccount.Degiro.Dto;

public class SaleAllocation
{
	public decimal QuantitySold { get; set; }
	public decimal PurchasePricePerUnit { get; set; }
	public DateTime PurchaseDate { get; set; }
	public decimal QuantityPurchased { get; set; }
	public ExchangeRateDetails? PurchaseExchangeRate { get; set; }
	public decimal GainLossPerUnit { get; set; }
	public decimal TotalGainLoss { get; set; }
}
