using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Degiro.Services;

public class DegiroRolesEnricher(IConfiguration configuration) : IRolesEnricher
{
    private const string DegiroRole = "degiro";

    public Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        var roles = new List<string>();
        if (configuration.IsSuperAdmin(userId))
        {
            roles.Add(DegiroRole);
        }
        return Task.FromResult(currentRoles.Concat(roles));
    }
}
