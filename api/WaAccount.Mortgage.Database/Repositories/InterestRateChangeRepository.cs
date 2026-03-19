using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IInterestRateChangeRepository
{
    /// <summary>
    /// Replaces all interest rate changes for a mortgage with the provided list.
    /// Passing an empty list clears all existing rate changes.
    /// </summary>
    Task ReplaceAllAsync(int mortgageId, List<InterestRateChange> changes, CancellationToken cancellationToken = default);
}

public class InterestRateChangeRepository(MortgageDbContext dbContext) : IInterestRateChangeRepository
{
    public async Task ReplaceAllAsync(int mortgageId, List<InterestRateChange> changes, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.InterestRateChanges
            .Where(c => c.MortgageId == mortgageId)
            .ToListAsync(cancellationToken);

        dbContext.InterestRateChanges.RemoveRange(existing);
        dbContext.InterestRateChanges.AddRange(changes);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

