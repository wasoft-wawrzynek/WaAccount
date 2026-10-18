using Microsoft.EntityFrameworkCore;
using WaAccount.Investments.Database.Models;

namespace WaAccount.Investments.Database.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default);

    Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default);
}

public class UserRepository(InvestmentsDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
    }

    public async Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            Id = userId,
            DisplayName = displayName,
            IdentityProvider = identityProvider,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return user;
    }

    public async Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .OrderBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
