using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Services;

public class MortgageRolesEnricher(IUserRepository userRepository) : IRolesEnricher
{
    private const string MortgageRole = "mortgage";
    private const string AdminRole = "mortgage-admin";

    public async Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        var roles = currentRoles.Append(MortgageRole);

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user?.IsAdmin == true)
        {
            roles = roles.Append(AdminRole);
        }

        return roles;
    }
}
