using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;

namespace WaAccount.Degiro.Services;

public interface IDegiroAccessService
{
    /// <summary>Returns true if the given user is allowed to access the Degiro module.</summary>
    Task<bool> IsEnabledAsync(string userId, CancellationToken cancellationToken = default);
}

public class DegiroAccessService(IConfiguration configuration) : IDegiroAccessService, IRolesEnricher
{
    private const string DegiroRole = "degiro";

    public Task<bool> IsEnabledAsync(string userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(configuration.IsSuperAdmin(userId));
    }

    public async Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        if (await IsEnabledAsync(userId, cancellationToken))
            return currentRoles.Append(DegiroRole);
        return currentRoles;
    }
}
