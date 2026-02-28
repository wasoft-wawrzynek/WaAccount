namespace WaAccount.Degiro.Services.TransactionProcessors;

public class DegiroCsvRow
{
	public int RowIndex { get; set; }
	public string ImportKey { get; set; } = null!;
	public DateTime TransactionDateTime { get; set; }
	public DateTime ExecutionDate { get; set; }
	public string? ProductName { get; set; }
	public string? Isin { get; set; }
	public string Description { get; set; } = null!;
	public decimal? ExchangeRate { get; set; }
	public string? ChangeCurrency { get; set; }
	public decimal? ChangeAmount { get; set; }
	public string? BalanceCurrency { get; set; }
	public decimal? BalanceAmount { get; set; }
	public string? OrderId { get; set; }
}
