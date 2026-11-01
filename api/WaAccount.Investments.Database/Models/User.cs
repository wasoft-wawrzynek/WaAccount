namespace WaAccount.Investments.Database.Models;

public class User
{
    public string Id { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string IdentityProvider { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public ICollection<InvestmentAccount> Accounts { get; set; } = new List<InvestmentAccount>();

    public ICollection<InvestmentOperation> Operations { get; set; } = new List<InvestmentOperation>();
}
