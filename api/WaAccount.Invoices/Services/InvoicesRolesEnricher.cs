using WaAccount.Common.Auth;

namespace WaAccount.Invoices.Services;

public class InvoicesRolesEnricher : IRolesEnricher
{
    private const string InvoicesRole = "invoices";

    public Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(currentRoles.Append(InvoicesRole));
    }
}
