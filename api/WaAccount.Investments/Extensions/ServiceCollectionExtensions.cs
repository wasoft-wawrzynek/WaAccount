using Microsoft.Extensions.DependencyInjection;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Database.Repositories.InMemory;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvestments(this IServiceCollection services)
    {
        services.AddSingleton<ITransactionRepository, TransactionRepository>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddScoped<IReportsService, ReportsService>();

        return services;
    }
}
