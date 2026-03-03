namespace WaAccount.Degiro.Dto;

public class Dividend
{
	public string? ProductName { get; set; }
	public string? ProductIsin { get; set; }
	public string CurrencyCode { get; set; } = null!;
	public DateTime TransactionDate { get; set; }
	public decimal Amount { get; set; }
	public string? Description { get; set; }
	public ExchangeRateDetails? ExchangeRate { get; set; }
}
