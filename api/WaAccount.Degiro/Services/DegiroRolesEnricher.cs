using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Degiro.Services;

public class DegiroRolesEnricher(IConfiguration configuration) : IRolesEnricher
{
    private const string DegiroRole = "degiro";

    public Task<IEnumerable<string>> EnrichAsync(string userEmail, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        var roles = new List<string>();
        if (configuration.IsSuperAdmin(userEmail))
        {
            roles.Add(DegiroRole);
        }
        return Task.FromResult(currentRoles.Concat(roles));
    }
}
