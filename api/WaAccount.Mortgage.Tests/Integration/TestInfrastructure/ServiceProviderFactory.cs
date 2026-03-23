using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Mortgage.Database;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Queries;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Tests.Integration;

internal static class ServiceProviderFactory
{
    public static ServiceProvider Create(string? databaseName = null)
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddDbContext<MortgageDbContext>(options =>
            options.UseInMemoryDatabase(databaseName ?? $"mortgage-it-{Guid.NewGuid():N}"));

        services.AddScoped<IMortgageRepository, MortgageRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IInterestRateChangeRepository, InterestRateChangeRepository>();
        services.AddScoped<IOverpaymentRepository, OverpaymentRepository>();
        services.AddScoped<ITrancheRepository, TrancheRepository>();
        services.AddScoped<IScheduleRebuildService, ScheduleRebuildService>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetMortgagesQuery>());

        return services.BuildServiceProvider();
    }
}
