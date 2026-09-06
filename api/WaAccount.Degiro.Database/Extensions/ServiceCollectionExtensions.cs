using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Degiro.Database.Repositories;

namespace WaAccount.Degiro.Database.Extensions;

public static class ServiceCollectionExtensions
{
    private const string SchemaName = "degiro";

    public static IServiceCollection AddDegiroDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetSection("Degiro")["ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configuration value 'Degiro:ConnectionString' is missing or empty.");
        }

        services.AddDbContext<InvestmentsDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", SchemaName)));
        services.AddRepositories();

        return services;
    }

    public static IServiceProvider MigrateDegiroDatabase(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InvestmentsDbContext>();
        dbContext.Database.Migrate();

        return serviceProvider;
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
}
