using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IInterestRateChangeRepository
{
    /// <summary>
    /// Adds a new interest rate change.
    /// </summary>
    Task<InterestRateChange> AddAsync(InterestRateChange change, CancellationToken cancellationToken = default);
}

public class InterestRateChangeRepository(MortgageDbContext dbContext) : IInterestRateChangeRepository
{
    public async Task<InterestRateChange> AddAsync(InterestRateChange change, CancellationToken cancellationToken = default)
    {
        dbContext.InterestRateChanges.Add(change);
        await dbContext.SaveChangesAsync(cancellationToken);
        return change;
    }
}
