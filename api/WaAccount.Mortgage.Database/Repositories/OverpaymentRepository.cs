using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IOverpaymentRepository
{
    /// <summary>
    /// Adds a new overpayment record.
    /// </summary>
    Task<Overpayment> AddAsync(Overpayment overpayment, CancellationToken cancellationToken = default);
}

public class OverpaymentRepository(MortgageDbContext dbContext) : IOverpaymentRepository
{
    public async Task<Overpayment> AddAsync(Overpayment overpayment, CancellationToken cancellationToken = default)
    {
        dbContext.Overpayments.Add(overpayment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return overpayment;
    }
}
