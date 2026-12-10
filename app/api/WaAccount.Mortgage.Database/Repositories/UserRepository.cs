using Microsoft.EntityFrameworkCore;
using WaAccount.Mortgage.Database.Models;

namespace WaAccount.Mortgage.Database.Repositories;

public interface IUserRepository
{
    /// <summary>
    /// Returns the user with their mortgages, or null.
    /// </summary>
    Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a user with the identity provider's id and display name.
    /// </summary>
    Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns up to maxResults users whose display name contains the term (case-insensitive), ordered by name.
    /// </summary>
    Task<List<User>> SearchByDisplayNameAsync(string searchTerm, int maxResults = 20, CancellationToken cancellationToken = default);

    /// <summary>Returns a paginated list of all users with their mortgage count, optionally filtered by display name.</summary>
    Task<(List<(User User, int MortgageCount)> Items, int TotalCount)> GetAllAsync(string? filter, int skip, int take, CancellationToken cancellationToken = default);
}

public class UserRepository(MortgageDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Mortgages)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            Id = userId,
            DisplayName = displayName,
            IdentityProvider = identityProvider
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return user;
    }

    public async Task<List<User>> SearchByDisplayNameAsync(string searchTerm, int maxResults = 20, CancellationToken cancellationToken = default)
    {
        var lower = searchTerm.ToLower();
        return await dbContext.Users
            .AsNoTracking()
            .Where(u => u.DisplayName.ToLower().Contains(lower))
            .OrderBy(u => u.DisplayName)
            .Take(maxResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<(User User, int MortgageCount)> Items, int TotalCount)> GetAllAsync(string? filter, int skip, int take, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var lower = filter.ToLower();
            query = query.Where(u => u.DisplayName.ToLower().Contains(lower));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var results = await query
            .OrderBy(u => u.DisplayName)
            .Skip(skip)
            .Take(take)
            .Select(u => new { User = u, MortgageCount = u.Mortgages.Count })
            .ToListAsync(cancellationToken);

        return (results.Select(r => (r.User, r.MortgageCount)).ToList(), totalCount);
    }
}