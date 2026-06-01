using Microsoft.EntityFrameworkCore;
using WaAccount.Degiro.Database.Models;

namespace WaAccount.Degiro.Database.Repositories;

public interface IUserRepository
{
	Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);
	Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default);
}

public class UserRepository(InvestmentsDbContext dbContext) : IUserRepository
{
	private readonly InvestmentsDbContext _dbContext = dbContext;

	public async Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
	{
		return await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
	}

	public async Task<User> AddAsync(string userId, string displayName, string identityProvider, CancellationToken cancellationToken = default)
	{
		var user = new User
		{
			Id = userId,
			DisplayName = displayName,
			IdentityProvider = identityProvider
		};

		_dbContext.Users.Add(user);
		await _dbContext.SaveChangesAsync(cancellationToken);

		return user;
	}
}
