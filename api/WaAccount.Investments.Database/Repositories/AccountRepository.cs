using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IAccountRepository
{
    Task<List<Account>> GetByUserIdAsync(string userId, bool includeInactive, CancellationToken cancellationToken = default);

    Task<Account?> GetByIdAsync(int accountId, string userId, CancellationToken cancellationToken = default);

    Task<List<Account>> GetByIdsAsync(string userId, IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken = default);

    Task<Account> AddAsync(Account account, CancellationToken cancellationToken = default);

    Task UpdateAsync(Account account, CancellationToken cancellationToken = default);
}

public class AccountRepository(InvestmentsDbContext dbContext) : IAccountRepository
{
    public async Task<List<Account>> GetByUserIdAsync(string userId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Accounts
            .AsNoTracking()
            .Where(item => item.UserId == userId);

        if (!includeInactive)
        {
            query = query.Where(item => item.IsActive);
        }

        return await query
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Account?> GetByIdAsync(int accountId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == accountId && item.UserId == userId, cancellationToken);
    }

    public async Task<List<Account>> GetByIdsAsync(string userId, IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken = default)
    {
        if (accountIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Accounts
            .AsNoTracking()
            .Where(item => item.UserId == userId && accountIds.Contains(item.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<Account> AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        dbContext.Accounts.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task UpdateAsync(Account account, CancellationToken cancellationToken = default)
    {
        dbContext.Accounts.Update(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}