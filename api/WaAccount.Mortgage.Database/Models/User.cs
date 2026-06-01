namespace WaAccount.Mortgage.Database.Models;

public class User
{
    public string Id { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string IdentityProvider { get; set; } = null!;

    public bool IsAdmin { get; set; }

    public ICollection<Mortgage> Mortgages { get; set; } = new List<Mortgage>();
}