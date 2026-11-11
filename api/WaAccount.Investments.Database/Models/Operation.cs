namespace WaAccount.Investments.Database.Models;

public class Operation
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public OperationType Type { get; set; }

    public DateTime Date { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;

    public ICollection<InternalOperationEntry> InternalOperationEntries { get; set; } = new List<InternalOperationEntry>();

    public ICollection<ExternalOperationEntry> ExternalOperationEntries { get; set; } = new List<ExternalOperationEntry>();
}