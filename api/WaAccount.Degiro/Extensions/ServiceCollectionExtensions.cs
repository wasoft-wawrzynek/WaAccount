using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Degiro.Database.Extensions;
using WaAccount.Degiro.Services;

namespace WaAccount.Degiro.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDegiro(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDegiroDatabase(configuration);
        
        services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>();
        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddScoped<IImportService, ImportService>();
        
        return services;
    }
}
