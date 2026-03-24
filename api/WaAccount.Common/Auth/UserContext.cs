using System.Collections.ObjectModel;

namespace WaAccount.Common.Auth;

public class UserContext
{
    public bool IsAuthenticated { get; private set; }
    public string? UserId { get; private set; }
    public string? UserEmail { get; private set; }
    public string? IdentityProvider { get; private set; }
    public IReadOnlyList<Claim> Claims { get; private set; } = new ReadOnlyCollection<Claim>(Array.Empty<Claim>());

    public void SetPrincipal(ClientPrincipal principal)
    {
        IsAuthenticated = true;
        UserId = principal.UserId;
        UserEmail = principal.UserDetails;
        IdentityProvider = principal.IdentityProvider;
        Claims = new ReadOnlyCollection<Claim>(principal.Claims);
    }
}
