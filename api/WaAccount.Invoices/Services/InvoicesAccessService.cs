using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Invoices.Services;

public interface IInvoicesAccessService
{
    /// <summary>Returns true if the given user is allowed to access the Invoices module.</summary>
    Task<bool> IsEnabledAsync(string userName, CancellationToken cancellationToken = default);
}

public class InvoicesAccessService(IConfiguration configuration) : IInvoicesAccessService, IRolesEnricher
{
    private const string InvoicesRole = "invoices";

    public Task<bool> IsEnabledAsync(string userName, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(configuration.IsSuperAdmin(userName));
    }

    public async Task<IEnumerable<string>> EnrichAsync(string userName, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        if (await IsEnabledAsync(userName, cancellationToken))
            return currentRoles.Append(InvoicesRole);
        return currentRoles;
    }
}
