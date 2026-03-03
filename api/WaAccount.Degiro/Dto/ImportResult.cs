namespace WaAccount.Degiro.Dto;

public class ImportResult
{
	public int TransactionsImported { get; set; }
	public int PurchaseLotsCreated { get; set; }
	public int LotAllocationsCreated { get; set; }
	public int DuplicatesSkipped { get; set; }
	public List<string> Warnings { get; set; } = new();
	public List<string> Errors { get; set; } = new();
}
