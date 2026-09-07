using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IRetirementAccountRepository
{
    /// <summary>Returns all active accounts for the specified user, ordered by SortOrder.</summary>
    Task<List<RetirementAccount>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Returns a single account by id (any user), for ownership checks.</summary>
    Task<RetirementAccount?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Returns a single account including its transactions for the specified user.</summary>
    Task<RetirementAccount?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>Returns accounts by a set of IDs (used for shared/read-only views).</summary>
    Task<List<RetirementAccount>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);

    /// <summary>Adds a new account.</summary>
    Task<RetirementAccount> AddAsync(RetirementAccount account, CancellationToken cancellationToken = default);

    /// <summary>Updates account metadata.</summary>
    Task UpdateAsync(RetirementAccount account, CancellationToken cancellationToken = default);
}

public class RetirementAccountRepository(InvestmentsDbContext dbContext) : IRetirementAccountRepository
{
    public async Task<List<RetirementAccount>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.RetirementAccounts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<RetirementAccount?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.RetirementAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<RetirementAccount?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.RetirementAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);
    }

    public async Task<List<RetirementAccount>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var idSet = ids.ToHashSet();
        return await dbContext.RetirementAccounts
            .AsNoTracking()
            .Where(a => idSet.Contains(a.Id))
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<RetirementAccount> AddAsync(RetirementAccount account, CancellationToken cancellationToken = default)
    {
        dbContext.RetirementAccounts.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task UpdateAsync(RetirementAccount account, CancellationToken cancellationToken = default)
    {
        dbContext.RetirementAccounts.Update(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
