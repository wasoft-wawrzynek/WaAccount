using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IInvestmentOperationRepository
{
    Task<List<InvestmentOperation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<List<InvestmentOperation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default);

    Task<(List<InvestmentOperation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
        string userId,
        IReadOnlyCollection<InvestmentOperationType> types,
        int? year,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<InvestmentOperation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default);

    Task<bool> HasInterestAccrualAsync(int destinationAccountId, int year, CancellationToken cancellationToken = default);

    Task<InvestmentOperation> AddAsync(InvestmentOperation operation, CancellationToken cancellationToken = default);

    Task UpdateAsync(InvestmentOperation operation, CancellationToken cancellationToken = default);

    Task DeleteAsync(InvestmentOperation operation, CancellationToken cancellationToken = default);
}

public class InvestmentOperationRepository(InvestmentsDbContext dbContext) : IInvestmentOperationRepository
{
    public async Task<List<InvestmentOperation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.Date)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<InvestmentOperation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .Where(item =>
                item.UserId == userId &&
                (item.SourceAccountId == accountId || item.DestinationAccountId == accountId))
            .OrderBy(item => item.Date)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<InvestmentOperation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
        string userId,
        IReadOnlyCollection<InvestmentOperationType> types,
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
        var items = await query
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<InvestmentOperation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == operationId && item.UserId == userId, cancellationToken);
    }

    public async Task<bool> HasInterestAccrualAsync(int destinationAccountId, int year, CancellationToken cancellationToken = default)
    {
        return await dbContext.Operations
            .AsNoTracking()
            .AnyAsync(item =>
                item.DestinationAccountId == destinationAccountId &&
                item.InterestYear == year &&
                item.Type == InvestmentOperationType.LoanInterestAccrual,
                cancellationToken);
    }

    public async Task<InvestmentOperation> AddAsync(InvestmentOperation operation, CancellationToken cancellationToken = default)
    {
        dbContext.Operations.Add(operation);
        await dbContext.SaveChangesAsync(cancellationToken);
        return operation;
    }

    public async Task UpdateAsync(InvestmentOperation operation, CancellationToken cancellationToken = default)
    {
        dbContext.Operations.Update(operation);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(InvestmentOperation operation, CancellationToken cancellationToken = default)
    {
        dbContext.Operations.Remove(operation);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
