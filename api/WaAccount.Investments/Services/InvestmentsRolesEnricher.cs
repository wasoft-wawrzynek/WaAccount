using WaAccount.Common.Auth;

namespace WaAccount.Investments.Services;

public class InvestmentsRolesEnricher : IRolesEnricher
{
    private const string InvestmentsRole = "investments";

    public Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        if (currentRoles.Contains(InvestmentsRole, StringComparer.Ordinal))
        {
            return Task.FromResult(currentRoles);
        }

        return Task.FromResult(currentRoles.Append(InvestmentsRole));
    }
}
