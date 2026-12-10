using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Investments.Database.Repositories;

namespace WaAccount.Investments.Database.Extensions;

public static class ServiceCollectionExtensions
{
    private const string SchemaName = "investments";

    public static IServiceCollection AddInvestmentsDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetSection("Investments")["ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configuration value 'Investments:ConnectionString' is missing or empty.");
        }

        services.AddDbContext<InvestmentsDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", SchemaName)));
        services.AddRepositories();

        return services;
    }

    public static IServiceProvider MigrateInvestmentsDatabase(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InvestmentsDbContext>();
        dbContext.Database.Migrate();

        return serviceProvider;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<IOperationRepository, OperationRepository>();
        return services;
    }
}
