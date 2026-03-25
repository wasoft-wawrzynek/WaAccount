using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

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
    /// Adds a new mortgage with its tranches.
    /// </summary>
    Task<Models.Mortgage> AddAsync(Models.Mortgage mortgage, CancellationToken cancellationToken = default);
}

public class MortgageRepository(MortgageDbContext dbContext) : IMortgageRepository
{
    public async Task<List<Models.Mortgage>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Mortgages
            .AsNoTracking()
            .Include(m => m.Disbursements)
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Models.Mortgage?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Mortgages
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.Disbursements)
            .Include(m => m.InterestRateChanges)
            .Include(m => m.Overpayments)
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId, cancellationToken);
    }

    public async Task<Models.Mortgage> AddAsync(Models.Mortgage mortgage, CancellationToken cancellationToken = default)
    {
        dbContext.Mortgages.Add(mortgage);
        await dbContext.SaveChangesAsync(cancellationToken);
        return mortgage;
    }
}
