namespace WaAccount.Investments.Database.Models;

public class InternalOperationEntry
{
    public int Id { get; set; }

    public int OperationId { get; set; }

    public int AccountId { get; set; }

    public decimal Amount { get; set; }

    public Operation Operation { get; set; } = null!;

    public Account Account { get; set; } = null!;
}
