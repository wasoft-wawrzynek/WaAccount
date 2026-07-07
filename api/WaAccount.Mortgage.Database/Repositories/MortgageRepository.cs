using Microsoft.EntityFrameworkCore;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IMortgageRepository
{
    /// <summary>
    /// Returns all mortgages for the specified user.
    /// </summary>
    Task<List<Models.Mortgage>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single mortgage with tranches, interest rate changes, and overpayments for the specified user.
    /// </summary>
    Task<Models.Mortgage?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single mortgage with users for admin operations (no user scoping).
    /// </summary>
    Task<Models.Mortgage?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a paginated list of all mortgages with owner info, optionally filtered by name or owner email.
    /// </summary>
    Task<(List<Models.Mortgage> Items, int TotalCount)> GetAllAsync(string? filter, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all mortgages with owner info and users, optionally filtered by name or owner email.
    /// </summary>
    Task<List<Models.Mortgage>> GetAllAsync(string? filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new mortgage with its tranches and grants access to the owner user.
    /// </summary>
    Task<Models.Mortgage> AddAsync(Models.Mortgage mortgage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grants access to a mortgage for a user.
    /// </summary>
    Task AddUserAccessAsync(int mortgageId, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes access to a mortgage for a user.
    /// </summary>
    Task RemoveUserAccessAsync(int mortgageId, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the settings of the specified mortgage.
    /// </summary>
    Task UpdateSettingsAsync(int mortgageId, string userId, decimal? targetMonthlyPayment, CancellationToken cancellationToken = default);
}

public class MortgageRepository(MortgageDbContext dbContext) : IMortgageRepository
{
    public async Task<List<Models.Mortgage>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Mortgages
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.Users)
            .Include(m => m.Disbursements)
            .Where(m => m.Users.Any(u => u.Id == userId))
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Models.Mortgage?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Mortgages
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.Users)
            .Include(m => m.Disbursements)
            .Include(m => m.InterestRateChanges)
            .Include(m => m.Overpayments)
            .FirstOrDefaultAsync(m => m.Id == id && m.Users.Any(u => u.Id == userId), cancellationToken);
    }

    public async Task<Models.Mortgage?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Mortgages
            .AsNoTracking()
            .Include(m => m.Owner)
            .Include(m => m.Users)
            .Include(m => m.Disbursements)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async Task<(List<Models.Mortgage> Items, int TotalCount)> GetAllAsync(string? filter, int skip, int take, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Mortgages
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.Owner)
            .Include(m => m.Users)
            .Include(m => m.Disbursements)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var lower = filter.ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(lower) || m.Owner.DisplayName.ToLower().Contains(lower));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<List<Models.Mortgage>> GetAllAsync(string? filter, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Mortgages
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.Owner)
            .Include(m => m.Users)
            .Include(m => m.Disbursements)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var lower = filter.ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(lower) || m.Owner.DisplayName.ToLower().Contains(lower));
        }

        return await query.OrderBy(m => m.Name).ToListAsync(cancellationToken);
    }

    public async Task<Models.Mortgage> AddAsync(Models.Mortgage mortgage, CancellationToken cancellationToken = default)
    {
        var owner = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == mortgage.OwnerId, cancellationToken)
            ?? throw new InvalidOperationException($"User {mortgage.OwnerId} not found.");

        mortgage.Owner = owner;
        mortgage.Users.Add(owner);
        dbContext.Mortgages.Add(mortgage);

        await dbContext.SaveChangesAsync(cancellationToken);
        return mortgage;
    }

    public async Task AddUserAccessAsync(int mortgageId, string userId, CancellationToken cancellationToken = default)
    {
        var mortgage = await dbContext.Mortgages
            .Include(m => m.Users)
            .FirstOrDefaultAsync(m => m.Id == mortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {mortgageId} not found.");

        var targetUser = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException($"User {userId} not found.");

        if (mortgage.Users.Any(u => u.Id == userId))
        {
            return;
        }

        mortgage.Users.Add(targetUser);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveUserAccessAsync(int mortgageId, string userId, CancellationToken cancellationToken = default)
    {
        var mortgage = await dbContext.Mortgages
            .Include(m => m.Users)
            .FirstOrDefaultAsync(m => m.Id == mortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {mortgageId} not found.");

        var user = mortgage.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
        {
            return;
        }

        mortgage.Users.Remove(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateSettingsAsync(int mortgageId, string userId, decimal? targetMonthlyPayment, CancellationToken cancellationToken = default)
    {
        var mortgage = await dbContext.Mortgages
            .FirstOrDefaultAsync(m => m.Id == mortgageId && m.Users.Any(u => u.Id == userId), cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {mortgageId} not found.");

        mortgage.TargetMonthlyPayment = targetMonthlyPayment;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
