using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Degiro.Database.Repositories;

namespace WaAccount.Degiro.Database.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDegiroDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetSection("Degiro")["ConnectionString"];

        services.AddDbContext<InvestmentsDbContext>(options => options.UseNpgsql(connectionString));
        services.Migrate();
        services.AddRepositories();

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
        services.AddScoped<IFinancialProductRepository, FinancialProductRepository>();
        services.AddScoped<ILotAllocationRepository, LotAllocationRepository>();
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<IPurchaseLotRepository, PurchaseLotRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        return services;
    }

    private static IServiceCollection Migrate(this IServiceCollection services)
    {
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InvestmentsDbContext>();
        dbContext.Database.Migrate();

        return services;
    }
}
