using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Mortgage.Database.Extensions;
using WaAccount.Mortgage.Queries;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMortgage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMortgageDatabase(configuration);
        services.AddScoped<IMortgageProjectionService, MortgageProjectionService>();
        services.AddScoped<IRolesEnricher, MortgageRolesEnricher>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetMortgagesQuery>());

        return services;
    }

    public static IServiceProvider RunMortgage(this IServiceProvider serviceProvider)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var shouldMigrate = configuration.GetValue<bool?>("RunMigrations") ?? false;
        if (!shouldMigrate)
        {
            return serviceProvider;
        }

        serviceProvider.MigrateMortgageDatabase();
        return serviceProvider;
    }
}
