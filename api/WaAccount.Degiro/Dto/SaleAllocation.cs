namespace WaAccount.Degiro.Dto;

public class SaleAllocation
{
	public decimal QuantitySold { get; set; }
	public decimal PurchasePricePerUnit { get; set; }
	public DateTime PurchaseDate { get; set; }
	public decimal QuantityPurchased { get; set; }
	public ExchangeRateDetails? PurchaseExchangeRate { get; set; }
	public decimal ResultPerUnit { get; set; }
	public decimal ResultPerUnitPln { get; set; }
	public decimal TotalResult { get; set; }
	public decimal TotalResultPln { get; set; }
}
