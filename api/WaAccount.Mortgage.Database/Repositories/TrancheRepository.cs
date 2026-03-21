using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface ITrancheRepository
{
    /// <summary>
    /// Returns a tranche by ID for the specified mortgage.
    /// </summary>
    Task<MortgageTranche?> GetByIdAsync(int trancheId, int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists changes to an existing tranche.
    /// </summary>
    Task UpdateAsync(MortgageTranche tranche, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all tranches for the specified mortgage.
    /// </summary>
    Task<List<MortgageTranche>> GetByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default);
}

public class TrancheRepository(MortgageDbContext dbContext) : ITrancheRepository
{
    public async Task<MortgageTranche?> GetByIdAsync(int trancheId, int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.MortgageTranches
            .FirstOrDefaultAsync(t => t.Id == trancheId && t.MortgageId == mortgageId, cancellationToken);
    }

    public async Task UpdateAsync(MortgageTranche tranche, CancellationToken cancellationToken = default)
    {
        dbContext.MortgageTranches.Update(tranche);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<MortgageTranche>> GetByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.MortgageTranches
            .Where(tranche => tranche.MortgageId == mortgageId)
            .OrderBy(tranche => tranche.Id)
            .ToListAsync(cancellationToken);
    }
}
