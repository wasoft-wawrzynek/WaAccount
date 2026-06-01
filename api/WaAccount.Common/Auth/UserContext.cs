using System.Collections.ObjectModel;

namespace WaAccount.Common.Auth;

public class UserContext
{
    public bool IsAuthenticated { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string? IdentityProvider { get; private set; }
    public IReadOnlyList<Claim> Claims { get; private set; } = new ReadOnlyCollection<Claim>(Array.Empty<Claim>());
    public IReadOnlyList<string> Roles { get; private set; } = new ReadOnlyCollection<string>(Array.Empty<string>());

    public bool IsInRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public void SetPrincipal(ClientPrincipal principal)
    {
        IsAuthenticated = true;
        UserId = principal.UserId;
        UserName = principal.UserDetails;
        IdentityProvider = principal.IdentityProvider;
        Claims = new ReadOnlyCollection<Claim>(principal.Claims);
        Roles = new ReadOnlyCollection<string>(principal.UserRoles);
    }
}
