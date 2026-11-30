using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface ILoanRepository
{
    Task<List<Loan>> GetByUserIdAsync(string userId, bool includeInactive, CancellationToken cancellationToken = default);

    Task<Loan?> GetByIdAsync(int loanId, string userId, CancellationToken cancellationToken = default);

    Task<Loan?> GetByAccountIdAsync(int accountId, string userId, CancellationToken cancellationToken = default);

    Task<Loan> AddAsync(Loan loan, CancellationToken cancellationToken = default);

    Task UpdateAsync(Loan loan, CancellationToken cancellationToken = default);
}

public class LoanRepository(InvestmentsDbContext dbContext) : ILoanRepository
{
    public async Task<List<Loan>> GetByUserIdAsync(string userId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Loans
            .AsNoTracking()
            .Include(item => item.Account)
            .Where(item => item.Account.UserId == userId);

        if (!includeInactive)
        {
            query = query.Where(item => item.Account.IsActive);
        }

        return await query
            .OrderBy(item => item.StartDate)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Loan?> GetByIdAsync(int loanId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Loans
            .AsNoTracking()
            .Include(item => item.Account)
            .FirstOrDefaultAsync(item => item.Id == loanId && item.Account.UserId == userId, cancellationToken);
    }

    public async Task<Loan?> GetByAccountIdAsync(int accountId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Loans
            .AsNoTracking()
            .Include(item => item.Account)
            .FirstOrDefaultAsync(item => item.AccountId == accountId && item.Account.UserId == userId, cancellationToken);
    }

    public async Task<Loan> AddAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        dbContext.Loans.Add(loan);
        await dbContext.SaveChangesAsync(cancellationToken);
        return loan;
    }

    public async Task UpdateAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        dbContext.Loans.Update(loan);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}