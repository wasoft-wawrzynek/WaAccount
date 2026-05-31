using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Degiro.Services;

public interface IDegiroAccessService
{
    /// <summary>Returns true if the given user is allowed to access the Degiro module.</summary>
    Task<bool> IsEnabledAsync(string userEmail, CancellationToken cancellationToken = default);
}

public class DegiroAccessService(IConfiguration configuration) : IDegiroAccessService, IRolesEnricher
{
    private const string DegiroRole = "degiro";

    public Task<bool> IsEnabledAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(configuration.IsSuperAdmin(userEmail));
    }

    public async Task<IEnumerable<string>> EnrichAsync(string userEmail, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        if (await IsEnabledAsync(userEmail, cancellationToken))
            return currentRoles.Append(DegiroRole);
        return currentRoles;
    }
}
