using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface ILoanRepository
{
    Task<List<Loan>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<Loan?> GetByIdAsync(int loanId, string userId, CancellationToken cancellationToken = default);

    Task<Loan> AddAsync(Loan loan, CancellationToken cancellationToken = default);

    Task UpdateAsync(Loan loan, CancellationToken cancellationToken = default);

    Task DeleteAsync(Loan loan, CancellationToken cancellationToken = default);
}

public class LoanRepository(InvestmentsDbContext dbContext) : ILoanRepository
{
    public async Task<List<Loan>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Loans
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Loan?> GetByIdAsync(int loanId, string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Loans
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == loanId && item.UserId == userId, cancellationToken);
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

    public async Task DeleteAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        dbContext.Loans.Remove(loan);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
