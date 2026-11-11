namespace WaAccount.Investments.Database.Models;

public class ExternalOperationEntry
{
    public int Id { get; set; }

    public int OperationId { get; set; }

    public decimal Amount { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public Operation Operation { get; set; } = null!;

    public Currency Currency { get; set; } = null!;
}
