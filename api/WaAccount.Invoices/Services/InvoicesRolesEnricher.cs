using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Invoices.Services;

public class InvoicesRolesEnricher(IConfiguration configuration) : IRolesEnricher
{
    private const string InvoicesRole = "invoices";

    public Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        var roles = new List<string>();
        if (configuration.IsSuperAdmin(userId))
        {
            roles.Add(InvoicesRole);
        }
        return Task.FromResult(currentRoles.Concat(roles));
    }
}
