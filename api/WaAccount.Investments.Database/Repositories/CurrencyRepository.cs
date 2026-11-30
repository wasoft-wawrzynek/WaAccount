using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface ICurrencyRepository
{
    Task<List<Currency>> GetAllAsync(CancellationToken cancellationToken = default);
}

public class CurrencyRepository(InvestmentsDbContext dbContext) : ICurrencyRepository
{
    public async Task<List<Currency>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Currencies
            .AsNoTracking()
            .OrderBy(item => item.Code)
            .ToListAsync(cancellationToken);
    }
}
