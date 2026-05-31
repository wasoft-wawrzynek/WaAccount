using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Queries;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Tests.Integration;

internal sealed class TestContextFactory : IAsyncDisposable
{
    private readonly ServiceProvider _serviceProvider;

    private TestContextFactory(ServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public static TestContextFactory Create(string? databaseName = null)
    {
        var services = new ServiceCollection();
        var dbName = databaseName ?? $"mortgage-it-{Guid.NewGuid():N}";

        services.AddLogging();

        services.AddDbContext<MortgageDbContext>(options =>
            options.UseInMemoryDatabase(dbName));

        services.AddScoped<IMortgageRepository, MortgageRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IScenarioRepository, ScenarioRepository>();
        services.AddScoped<IMortgageProjectionService, MortgageProjectionService>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetMortgagesQuery>());

        return new TestContextFactory(services.BuildServiceProvider());
    }

    public TestContext CreateContext(string userId)
    {
        AuthenticateAsync(userId).GetAwaiter().GetResult();
        var scope = _serviceProvider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        return new TestContext(sender, userRepository, userId);
    }

    public TestContext CreateAdminContext(string userId)
    {
        AuthenticateAsync(userId).GetAwaiter().GetResult();
        SetAdminAsync(userId).GetAwaiter().GetResult();
        var scope = _serviceProvider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        return new TestContext(sender, userRepository, userId, isAdmin: true);
    }

    public async Task AuthenticateAsync(string userId)
    {
        using var scope = _serviceProvider.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(new UserAuthenticatedNotification(userId, $"{userId}@example.com", "integration-tests"));
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }

    private async Task SetAdminAsync(string userId)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MortgageDbContext>();
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is not null)
        {
            user.IsAdmin = true;
            await dbContext.SaveChangesAsync();
        }
    }
}
