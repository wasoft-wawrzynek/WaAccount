using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IOverpaymentRepository
{
    /// <summary>
    /// Adds a new overpayment record.
    /// </summary>
    Task<Overpayment> AddAsync(Overpayment overpayment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the latest overpayment for the specified mortgage.
    /// </summary>
    Task<Overpayment?> GetLatestByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an overpayment by identifier.
    /// </summary>
    Task<bool> DeleteByIdAsync(int id, CancellationToken cancellationToken = default);
}

public class OverpaymentRepository(MortgageDbContext dbContext) : IOverpaymentRepository
{
    public async Task<Overpayment> AddAsync(Overpayment overpayment, CancellationToken cancellationToken = default)
    {
        dbContext.Overpayments.Add(overpayment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return overpayment;
    }

    public async Task<Overpayment?> GetLatestByMortgageIdAsync(int mortgageId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Overpayments
            .AsNoTracking()
            .Where(overpayment => overpayment.MortgageId == mortgageId)
            .OrderByDescending(overpayment => overpayment.CreatedAt)
            .ThenByDescending(overpayment => overpayment.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var overpayment = await dbContext.Overpayments
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (overpayment is null)
        {
            return false;
        }

        dbContext.Overpayments.Remove(overpayment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
