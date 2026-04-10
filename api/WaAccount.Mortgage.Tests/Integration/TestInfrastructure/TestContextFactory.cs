using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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

        services.AddLogging();

        services.AddDbContext<MortgageDbContext>(options =>
            options.UseInMemoryDatabase(databaseName ?? $"mortgage-it-{Guid.NewGuid():N}"));

        services.AddScoped<IMortgageRepository, MortgageRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IScenarioRepository, ScenarioRepository>();
        services.AddScoped<IMortgageProjectionService, MortgageProjectionService>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetMortgagesQuery>());

        return new TestContextFactory(services.BuildServiceProvider());
    }

    public TestContext CreateContext(string userId)
    {
        var scope = _serviceProvider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        return new TestContext(sender, userId);
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }
}
