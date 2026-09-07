using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public class AccountAccessRepository(InvestmentsDbContext dbContext)
{
    public async Task<List<AccountAccess>> GetByAccountAsync(int accountId, CancellationToken ct = default)
        => await dbContext.AccountAccesses
            .Where(a => a.AccountId == accountId)
            .ToListAsync(ct);

    public async Task<List<int>> GetAccessibleAccountIdsAsync(string userId, CancellationToken ct = default)
        => await dbContext.AccountAccesses
            .Where(a => a.SharedWithUserId == userId)
            .Select(a => a.AccountId)
            .ToListAsync(ct);

    public async Task<AccountAccess?> FindAsync(int accountId, string sharedWithUserId, CancellationToken ct = default)
        => await dbContext.AccountAccesses
            .FirstOrDefaultAsync(a => a.AccountId == accountId && a.SharedWithUserId == sharedWithUserId, ct);

    public async Task<int> AddAsync(AccountAccess access, CancellationToken ct = default)
    {
        dbContext.AccountAccesses.Add(access);
        await dbContext.SaveChangesAsync(ct);
        return access.Id;
    }

    public async Task RemoveAsync(int id, CancellationToken ct = default)
    {
        var entity = await dbContext.AccountAccesses.FindAsync([id], ct);
        if (entity != null)
        {
            dbContext.AccountAccesses.Remove(entity);
            await dbContext.SaveChangesAsync(ct);
        }
    }
}
