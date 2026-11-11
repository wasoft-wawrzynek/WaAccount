using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IOperationRepository
{
    Task<List<Operation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<List<Operation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default);

    Task<(List<Operation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
        string userId,
        IReadOnlyCollection<OperationType> types,
        int? year,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<Operation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default);

    Task<bool> HasInterestAccrualAsync(int loanAccountId, int year, CancellationToken cancellationToken = default);

    Task<Operation> AddAsync(Operation operation, CancellationToken cancellationToken = default);

    Task UpdateAsync(Operation operation, CancellationToken cancellationToken = default);

    Task DeleteAsync(Operation operation, CancellationToken cancellationToken = default);
}

public class OperationRepository(InvestmentsDbContext dbContext) : IOperationRepository
{
    public async Task<List<Operation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.Date)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Operation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .Where(item => item.UserId == userId && item.InternalOperationEntries.Any(entry => entry.AccountId == accountId))
            .OrderBy(item => item.Date)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Operation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
        string userId,
        IReadOnlyCollection<OperationType> types,
        int? year,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (types.Count == 0)
        {
            return ([], 0);
        }

        var query = dbContext.Operations
            .AsNoTracking()
            .Where(item => item.UserId == userId && types.Contains(item.Type));

        if (year.HasValue)
        {
            var periodStart = new DateTime(year.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var periodEnd = periodStart.AddYears(1);
            query = query.Where(item => item.Date >= periodStart && item.Date < periodEnd);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var operationIds = await query
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.Id)
            .Skip(skip)
            .Take(take)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        var items = await dbContext.Operations
            .AsNoTracking()
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .Where(item => operationIds.Contains(item.Id))
            .ToListAsync(cancellationToken);

        var orderedItems = items
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.Id)
            .ToList();

        return (orderedItems, totalCount);
    }

    public async Task<Operation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .FirstOrDefaultAsync(item => item.Id == operationId && item.UserId == userId, cancellationToken);
    }

    public async Task<bool> HasInterestAccrualAsync(int loanAccountId, int year, CancellationToken cancellationToken = default)
    {
        var periodStart = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEnd = periodStart.AddYears(1);

        return await dbContext.Operations
            .AsNoTracking()
            .AnyAsync(item =>
                item.Type == OperationType.LoanInterestAccrual &&
                item.Date >= periodStart &&
                item.Date < periodEnd &&
                item.InternalOperationEntries.Any(entry => entry.AccountId == loanAccountId && entry.Amount > 0),
                cancellationToken);
    }

    public async Task<Operation> AddAsync(Operation operation, CancellationToken cancellationToken = default)
    {
        dbContext.Operations.Add(operation);
        await dbContext.SaveChangesAsync(cancellationToken);
        return operation;
    }

    public async Task UpdateAsync(Operation operation, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Operations
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .FirstOrDefaultAsync(item => item.Id == operation.Id && item.UserId == operation.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operation.Id} not found.");

        existing.Type = operation.Type;
        existing.Date = operation.Date;
        existing.Description = operation.Description;

        dbContext.InternalOperationEntries.RemoveRange(existing.InternalOperationEntries);
        dbContext.ExternalOperationEntries.RemoveRange(existing.ExternalOperationEntries);
        existing.InternalOperationEntries.Clear();
        existing.ExternalOperationEntries.Clear();

        foreach (var entry in operation.InternalOperationEntries)
        {
            existing.InternalOperationEntries.Add(new InternalOperationEntry
            {
                AccountId = entry.AccountId,
                Amount = entry.Amount,
            });
        }

        foreach (var entry in operation.ExternalOperationEntries)
        {
            existing.ExternalOperationEntries.Add(new ExternalOperationEntry
            {
                Amount = entry.Amount,
                CurrencyCode = entry.CurrencyCode,
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Operation operation, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Operations
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .FirstOrDefaultAsync(item => item.Id == operation.Id && item.UserId == operation.UserId, cancellationToken);

        if (existing is null)
        {
            return;
        }

        dbContext.Operations.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}