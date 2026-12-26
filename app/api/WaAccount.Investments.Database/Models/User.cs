namespace WaAccount.Investments.Database.Models;

public class User
{
    public string Id { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string IdentityProvider { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public ICollection<Account> Accounts { get; set; } = new List<Account>();

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
