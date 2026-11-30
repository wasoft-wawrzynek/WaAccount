namespace WaAccount.Investments.Database.Models;

public class Currency
{
    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public ICollection<Account> Accounts { get; set; } = new List<Account>();

    public ICollection<Loan> Loans { get; set; } = new List<Loan>();

    public ICollection<ExternalOperationEntry> ExternalOperationEntries { get; set; } = new List<ExternalOperationEntry>();
}