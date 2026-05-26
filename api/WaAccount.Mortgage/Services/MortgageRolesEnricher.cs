using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Services;

public class MortgageRolesEnricher(IUserRepository userRepository) : IRolesEnricher
{
    private const string AdminRole = "admin";

    public async Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user?.IsAdmin == true)
        {
            return currentRoles.Append(AdminRole);
        }

        return currentRoles;
    }
}
