using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IInterestRateChangeRepository
{
    /// <summary>
    /// Adds a new interest rate change.
    /// </summary>
    Task<InterestRateChange> AddAsync(InterestRateChange change, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the latest interest rate change for the specified mortgage.
    /// </summary>
    Task<InterestRateChange?> GetLatestByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an interest rate change by identifier.
    /// </summary>
    Task<bool> DeleteByIdAsync(int id, CancellationToken cancellationToken = default);
}

public class InterestRateChangeRepository(MortgageDbContext dbContext) : IInterestRateChangeRepository
{
    public async Task<InterestRateChange> AddAsync(InterestRateChange change, CancellationToken cancellationToken = default)
    {
        dbContext.InterestRateChanges.Add(change);
        await dbContext.SaveChangesAsync(cancellationToken);
        return change;
    }

    public async Task<InterestRateChange?> GetLatestByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.InterestRateChanges
            .AsNoTracking()
            .Where(change => change.MortgageId == mortgageId)
            .OrderByDescending(change => change.CreatedAt)
            .ThenByDescending(change => change.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var change = await dbContext.InterestRateChanges
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (change is null)
        {
            return false;
        }

        dbContext.InterestRateChanges.Remove(change);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
