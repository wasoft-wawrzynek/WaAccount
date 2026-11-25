using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IOperationRepository
{
    Task<List<Operation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<List<Operation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// One page (newest first) of operations of the given kinds; filtering, counting and paging run in the database.
    /// The kind rules must match GetExternalFlowOperationsQuery's classification of loaded operations.
    /// </summary>
    Task<(List<Operation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
        string userId,
        IReadOnlyCollection<ExternalFlowKind> kinds,
        int? year,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<Operation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default);

    Task<bool> HasInterestAccrualAsync(int loanAccountId, int year, CancellationToken cancellationToken = default);

    /// <param name="valuationUpdates">Deltas of other market valuations to rewrite in the same save (see MarketValuationRebalancer).</param>
    Task<Operation> AddAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default);

    /// <param name="valuationUpdates">Deltas of other market valuations to rewrite in the same save (see MarketValuationRebalancer).</param>
    Task UpdateAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default);

    /// <param name="valuationUpdates">Deltas of other market valuations to rewrite in the same save (see MarketValuationRebalancer).</param>
    Task DeleteAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default);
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
        IReadOnlyCollection<ExternalFlowKind> kinds,
        int? year,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (kinds.Count == 0)
        {
            return ([], 0);
        }

        var deposits = kinds.Contains(ExternalFlowKind.Deposit);
        var withdrawals = kinds.Contains(ExternalFlowKind.Withdrawal);
        var disbursements = kinds.Contains(ExternalFlowKind.LoanDisbursement);
        var repayments = kinds.Contains(ExternalFlowKind.LoanRepayment);

        var query = dbContext.Operations
            .AsNoTracking()
            .Where(item => item.UserId == userId && (
                (deposits &&
                    item.Type == OperationType.ExternalFlow &&
                    item.ExternalOperationEntries.Any(entry => entry.Amount > 0)) ||
                (withdrawals &&
                    item.Type == OperationType.ExternalFlow &&
                    item.ExternalOperationEntries.Any(entry => entry.Amount < 0)) ||
                (disbursements &&
                    item.Type == OperationType.Transfer &&
                    item.InternalOperationEntries.Any(entry => entry.Amount > 0 && entry.Account.AccountType == AccountType.Loan) &&
                    item.InternalOperationEntries.Any(entry => entry.Amount < 0 && entry.Account.AccountType != AccountType.Loan)) ||
                (repayments &&
                    item.Type == OperationType.Transfer &&
                    item.InternalOperationEntries.Any(entry => entry.Amount < 0 && entry.Account.AccountType == AccountType.Loan) &&
                    item.InternalOperationEntries.Any(entry => entry.Amount > 0 && entry.Account.AccountType != AccountType.Loan))));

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

    public async Task<Operation> AddAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default)
    {
        var stagedEntries = await StageValuationUpdatesAsync(operation.UserId, valuationUpdates, cancellationToken);
        dbContext.Operations.Add(operation);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Don't leave the failed changes queued in the (scoped, shared) context;
            // otherwise every later SaveChanges on it would retry and fail again.
            Detach(operation);
            foreach (var entry in stagedEntries)
            {
                dbContext.Entry(entry).State = EntityState.Detached;
            }

            throw;
        }

        return operation;
    }

    /// <summary>Loads the valuations' entries tracked and sets their new deltas; the caller's SaveChanges persists them.</summary>
    private async Task<List<InternalOperationEntry>> StageValuationUpdatesAsync(
        string userId,
        IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates,
        CancellationToken cancellationToken)
    {
        if (valuationUpdates is null || valuationUpdates.Count == 0)
        {
            return [];
        }

        var deltaByOperationId = valuationUpdates.ToDictionary(item => item.OperationId, item => item.Delta);
        var operationIds = deltaByOperationId.Keys.ToList();
        var entries = await dbContext.InternalOperationEntries
            .Where(item =>
                operationIds.Contains(item.OperationId) &&
                item.Operation.UserId == userId &&
                item.Operation.Type == OperationType.MarketValuationAdjustment)
            .ToListAsync(cancellationToken);

        if (entries.Count != deltaByOperationId.Count || entries.Select(item => item.OperationId).Distinct().Count() != entries.Count)
        {
            throw new InvalidOperationException("Market valuations to rebalance were not found or have an unexpected number of entries.");
        }

        foreach (var entry in entries)
        {
            entry.Amount = deltaByOperationId[entry.OperationId];
        }

        return entries;
    }

    private void Detach(Operation operation)
    {
        // Detach the principal first so EF doesn't fix up (empty) its entry collections
        // when the dependents are detached; the caller's object stays intact.
        var internalEntries = operation.InternalOperationEntries.ToList();
        var externalEntries = operation.ExternalOperationEntries.ToList();

        dbContext.Entry(operation).State = EntityState.Detached;

        foreach (var entry in internalEntries)
        {
            dbContext.Entry(entry).State = EntityState.Detached;
        }

        foreach (var entry in externalEntries)
        {
            dbContext.Entry(entry).State = EntityState.Detached;
        }
    }

    public async Task UpdateAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Operations
            .Include(item => item.InternalOperationEntries)
            .Include(item => item.ExternalOperationEntries)
            .FirstOrDefaultAsync(item => item.Id == operation.Id && item.UserId == operation.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operation.Id} not found.");

        if (existing.Type != operation.Type)
        {
            throw new InvalidOperationException(
                $"Operation {operation.Id} is of type {existing.Type}; changing it to {operation.Type} is not allowed.");
        }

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

        await StageValuationUpdatesAsync(operation.UserId, valuationUpdates, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default)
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
        await StageValuationUpdatesAsync(operation.UserId, valuationUpdates, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}