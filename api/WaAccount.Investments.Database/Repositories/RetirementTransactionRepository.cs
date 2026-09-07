using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IRetirementTransactionRepository
{
    /// <summary>Returns all transactions for a specific account ordered by date descending.</summary>
    Task<List<RetirementTransaction>> GetByAccountIdAsync(int accountId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Returns all transactions for a user (all accounts).</summary>
    Task<List<RetirementTransaction>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Returns all transactions for a set of account IDs (used for shared/read-only views).</summary>
    Task<List<RetirementTransaction>> GetByAccountIdsAsync(IEnumerable<int> accountIds, CancellationToken cancellationToken = default);

    /// <summary>Adds a new transaction.</summary>
    Task<RetirementTransaction> AddAsync(RetirementTransaction transaction, CancellationToken cancellationToken = default);

    /// <summary>Deletes a transaction by id scoped to user.</summary>
    Task DeleteAsync(int id, string userId, CancellationToken cancellationToken = default);
}

public class RetirementTransactionRepository(InvestmentsDbContext dbContext) : IRetirementTransactionRepository
{
    public async Task<List<RetirementTransaction>> GetByAccountIdAsync(int accountId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.RetirementTransactions
            .AsNoTracking()
            .Where(t => (t.AccountId == accountId || t.TargetAccountId == accountId) && t.UserId == userId)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<RetirementTransaction>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.RetirementTransactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<RetirementTransaction>> GetByAccountIdsAsync(IEnumerable<int> accountIds, CancellationToken cancellationToken = default)
    {
        var idSet = accountIds.ToHashSet();
        return await dbContext.RetirementTransactions
            .AsNoTracking()
            .Where(t => (t.AccountId.HasValue && idSet.Contains(t.AccountId.Value))
                     || (t.TargetAccountId.HasValue && idSet.Contains(t.TargetAccountId.Value)))
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<RetirementTransaction> AddAsync(RetirementTransaction transaction, CancellationToken cancellationToken = default)
    {
        dbContext.RetirementTransactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
        return transaction;
    }

    public async Task DeleteAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.RetirementTransactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException($"Transaction {id} not found.");

        dbContext.RetirementTransactions.Remove(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
