using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IUserRepository
{
	/// <summary>
	/// Returns the user, or null.
	/// </summary>
	Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Adds a user with the identity provider's id and display name.
	/// </summary>
	Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default);
}

public class UserRepository(DegiroDbContext dbContext) : IUserRepository
{
	public async Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
	{
		return await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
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
}
