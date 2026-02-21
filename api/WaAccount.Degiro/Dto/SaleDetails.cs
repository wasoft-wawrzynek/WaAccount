namespace WaAccount.Degiro.Dto;

public class SaleDetails
{
	public string? ProductName { get; set; }
	public string? ProductIsin { get; set; }
	public string CurrencyCode { get; set; } = null!;
	public DateTime TransactionDate { get; set; }
	public decimal Amount { get; set; }
	public decimal? Price { get; set; }
	public decimal? Quantity { get; set; }
	public ExchangeRateDetails? ExchangeRate { get; set; }
	public decimal TotalResult { get; set; }
	public decimal TotalResultPln { get; set; }
	public List<SaleAllocation> Allocations { get; set; } = new();
}
