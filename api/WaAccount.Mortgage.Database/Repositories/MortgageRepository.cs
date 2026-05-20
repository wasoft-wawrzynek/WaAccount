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
    /// Adds a new mortgage with its tranches and grants access to the owner user.
    /// </summary>
    Task<Models.Mortgage> AddAsync(Models.Mortgage mortgage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grants access to a mortgage for a user.
    /// </summary>
    Task AddUserAccessAsync(int mortgageId, string userId, CancellationToken cancellationToken = default);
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
}
