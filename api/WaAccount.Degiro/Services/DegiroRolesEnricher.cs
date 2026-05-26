using WaAccount.Common.Auth;

namespace WaAccount.Degiro.Services;

public class DegiroRolesEnricher : IRolesEnricher
{
    private const string DegiroRole = "degiro";

    public Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(currentRoles.Append(DegiroRole));
    }
}
