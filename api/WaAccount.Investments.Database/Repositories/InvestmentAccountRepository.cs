using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IInvestmentAccountRepository
{
    Task<List<InvestmentAccount>> GetByUserIdAsync(string userId, bool includeArchived, CancellationToken cancellationToken = default);

    Task<InvestmentAccount?> GetByIdAsync(int accountId, string userId, CancellationToken cancellationToken = default);

    Task<List<InvestmentAccount>> GetByIdsAsync(string userId, IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken = default);

    Task<InvestmentAccount> AddAsync(InvestmentAccount account, CancellationToken cancellationToken = default);

    Task UpdateAsync(InvestmentAccount account, CancellationToken cancellationToken = default);
}

public class InvestmentAccountRepository(InvestmentsDbContext dbContext) : IInvestmentAccountRepository
{
    public async Task<List<InvestmentAccount>> GetByUserIdAsync(string userId, bool includeArchived, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Accounts
            .AsNoTracking()
            .Where(item => item.UserId == userId);

        if (!includeArchived)
        {
            query = query.Where(item => !item.IsArchived);
        }

        return await query
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<InvestmentAccount?> GetByIdAsync(int accountId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == accountId && item.UserId == userId, cancellationToken);
    }

    public async Task<List<InvestmentAccount>> GetByIdsAsync(string userId, IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken = default)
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

    public async Task<InvestmentAccount> AddAsync(InvestmentAccount account, CancellationToken cancellationToken = default)
    {
        dbContext.Accounts.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task UpdateAsync(InvestmentAccount account, CancellationToken cancellationToken = default)
    {
        dbContext.Accounts.Update(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
