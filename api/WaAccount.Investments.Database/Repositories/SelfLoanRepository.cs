using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface ISelfLoanRepository
{
    /// <summary>Returns all self-loans for the specified user including their transactions.</summary>
    Task<List<SelfLoan>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Returns a single self-loan with transactions scoped to user.</summary>
    Task<SelfLoan?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new self-loan.</summary>
    Task<SelfLoan> AddAsync(SelfLoan loan, CancellationToken cancellationToken = default);

    /// <summary>Adds a transaction to a self-loan.</summary>
    Task<SelfLoanTransaction> AddTransactionAsync(SelfLoanTransaction transaction, CancellationToken cancellationToken = default);

    /// <summary>Updates loan metadata.</summary>
    Task UpdateAsync(SelfLoan loan, CancellationToken cancellationToken = default);
}

public class SelfLoanRepository(InvestmentsDbContext dbContext) : ISelfLoanRepository
{
    public async Task<List<SelfLoan>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.SelfLoans
            .AsNoTracking()
            .Include(l => l.Transactions.OrderByDescending(t => t.Date))
            .Where(l => l.UserId == userId)
            .OrderBy(l => l.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<SelfLoan?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.SelfLoans
            .AsNoTracking()
            .Include(l => l.Transactions.OrderByDescending(t => t.Date))
            .FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId, cancellationToken);
    }

    public async Task<SelfLoan> AddAsync(SelfLoan loan, CancellationToken cancellationToken = default)
    {
        dbContext.SelfLoans.Add(loan);
        await dbContext.SaveChangesAsync(cancellationToken);
        return loan;
    }

    public async Task<SelfLoanTransaction> AddTransactionAsync(SelfLoanTransaction transaction, CancellationToken cancellationToken = default)
    {
        dbContext.SelfLoanTransactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);
        return transaction;
    }

    public async Task UpdateAsync(SelfLoan loan, CancellationToken cancellationToken = default)
    {
        dbContext.SelfLoans.Update(loan);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
