using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Database.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMortgageDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetSection("Mortgage")["ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configuration value 'Mortgage:ConnectionString' is missing or empty.");
        }

        services.AddDbContext<MortgageDbContext>(options => options.UseNpgsql(connectionString));
        services.AddRepositories();

        return services;
    }

    public static IServiceProvider MigrateMortgageDatabase(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MortgageDbContext>();
        dbContext.Database.Migrate();

        return serviceProvider;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IMortgageRepository, MortgageRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IInterestRateChangeRepository, InterestRateChangeRepository>();
        services.AddScoped<IOverpaymentRepository, OverpaymentRepository>();
        services.AddScoped<ITrancheRepository, TrancheRepository>();
        return services;
    }
}
