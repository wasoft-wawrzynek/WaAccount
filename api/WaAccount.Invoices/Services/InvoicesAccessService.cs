using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Invoices.Services;

public interface IInvoicesAccessService
{
    /// <summary>Returns true if the given user is allowed to access the Invoices module.</summary>
    Task<bool> IsEnabledAsync(string userEmail, CancellationToken cancellationToken = default);
}

public class InvoicesAccessService(IConfiguration configuration) : IInvoicesAccessService, IRolesEnricher
{
    private const string InvoicesRole = "invoices";

    public Task<bool> IsEnabledAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(configuration.IsSuperAdmin(userEmail));
    }

    public async Task<IEnumerable<string>> EnrichAsync(string userEmail, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        if (await IsEnabledAsync(userEmail, cancellationToken))
            return currentRoles.Append(InvoicesRole);
        return currentRoles;
    }
}
