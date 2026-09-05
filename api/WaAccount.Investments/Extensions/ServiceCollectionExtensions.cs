using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Investments.Database.Extensions;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;
using WaAccount.Degiro.Services;

namespace WaAccount.Investments.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvestments(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInvestmentsDatabase(configuration);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetAccountsQuery>());
        services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>();
        services.AddScoped<IInvestmentsAccessService, InvestmentsAccessService>();
        services.AddScoped<IRolesEnricher, InvestmentsAccessService>();

        return services;
    }

    public static IServiceProvider RunInvestments(this IServiceProvider serviceProvider)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var shouldMigrate = configuration.GetValue<bool?>("RunMigrations") ?? false;
        if (!shouldMigrate)
        {
            return serviceProvider;
        }

        serviceProvider.MigrateInvestmentsDatabase();
        return serviceProvider;
    }
}
