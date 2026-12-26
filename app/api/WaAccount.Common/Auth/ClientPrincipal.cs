namespace WaAccount.Common.Auth;

public class ClientPrincipal
{
    public string? UserId { get; set; }
    public string? UserDetails { get; set; }
    public string? IdentityProvider { get; set; }
    public List<string> UserRoles { get; set; } = new();
    public List<Claim> Claims { get; set; } = new();
}

public class Claim
{
    public string? Typ { get; set; }
    public string? Val { get; set; }
}
