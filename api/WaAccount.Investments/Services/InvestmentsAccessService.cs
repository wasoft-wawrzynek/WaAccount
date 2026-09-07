using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using WaAccount.Common.Auth;
using WaAccount.Investments.Database;

namespace WaAccount.Investments.Services;

public interface IInvestmentsAccessService
{
    /// <summary>Returns true if the user has access to the investments module.</summary>
    Task<bool> IsEnabledAsync(string userId, CancellationToken cancellationToken = default);
}

public class InvestmentsAccessService(IConfiguration configuration, InvestmentsDbContext dbContext) : IInvestmentsAccessService, IRolesEnricher
{
    private const string InvestmentsRole = "investments";

    public async Task<bool> IsEnabledAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (configuration.IsSuperAdmin(userId))
        {
            return true;
        }

        return await dbContext.RetirementAccounts
            .AnyAsync(a => a.UserId == userId, cancellationToken)
            || await dbContext.AccountAccesses
            .AnyAsync(a => a.SharedWithUserId == userId, cancellationToken);
    }

    public async Task<IEnumerable<string>> EnrichAsync(string userId, IEnumerable<string> currentRoles, CancellationToken cancellationToken = default)
    {
        if (await IsEnabledAsync(userId, cancellationToken))
            return currentRoles.Append(InvestmentsRole);
        return currentRoles;
    }
}
