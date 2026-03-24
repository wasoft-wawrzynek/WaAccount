using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<User> AddAsync(string userId, string email, string identityProvider, CancellationToken cancellationToken = default);
}

public class UserRepository(MortgageDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User> AddAsync(string userId, string email, string identityProvider, CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            Id = userId,
            Email = email,
            IdentityProvider = identityProvider
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return user;
    }
}