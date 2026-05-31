using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Database.Extensions;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Services;
using WaAccount.Degiro.Services.Import;
using WaAccount.Degiro.Services.TransactionProcessors;

namespace WaAccount.Degiro.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDegiro(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DegiroOptions>(configuration.GetSection(DegiroOptions.SectionName));
        services.Configure<GoogleApiOptions>(configuration.GetSection(GoogleApiOptions.SectionName));
        services.AddDegiroDatabase(configuration);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetSalesQuery>());

        services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>();
        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddSingleton<IImportJobStore, ImportJobStore>();

        services.AddCsvProcessors();
        services.AddScoped<DegiroAccessService>();
        services.AddScoped<IDegiroAccessService>(sp => sp.GetRequiredService<DegiroAccessService>());
        services.AddScoped<IRolesEnricher>(sp => sp.GetRequiredService<DegiroAccessService>());

        return services;
    }

    public static IServiceProvider RunDegiro(this IServiceProvider serviceProvider)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var shouldMigrate = configuration.GetValue<bool?>("RunMigrations") ?? false;
        if (!shouldMigrate)
        {
            return serviceProvider;
        }

        serviceProvider.MigrateDegiroDatabase();
        return serviceProvider;
    }

    private static IServiceCollection AddCsvProcessors(this IServiceCollection services)
    { 
        services.AddScoped<ITransactionProcessor, BuyTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, SaleTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, DividendTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, FeeTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, InterestTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, FxTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, TransferTransactionProcessor>();
        services.AddScoped<ITransactionProcessor, FundConversionTransactionProcessor>();
        
        services.AddScoped<ITransactionProcessorFactory, TransactionProcessorFactory>();

        return services;
    }
}
