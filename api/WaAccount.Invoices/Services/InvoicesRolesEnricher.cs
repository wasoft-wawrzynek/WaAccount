using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Invoices.Services;

public class InvoicesRolesEnricher(IConfiguration configuration) : IRolesEnricher
{
    private const string InvoicesRole = "invoices";

    public Task<IEnumerable<string>> EnrichAsync(string userEmail, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        var roles = new List<string>();
        if (configuration.IsSuperAdmin(userEmail))
        {
            roles.Add(InvoicesRole);
        }
        return Task.FromResult(currentRoles.Concat(roles));
    }
}
