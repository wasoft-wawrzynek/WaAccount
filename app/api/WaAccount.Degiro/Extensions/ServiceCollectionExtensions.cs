using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Common.Extensions;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Database.Extensions;
using WaAccount.Degiro.Queries;
using WaAccount.Degiro.Services;
using WaAccount.Degiro.Services.Export;
using WaAccount.Degiro.Services.Import;
using WaAccount.Degiro.Services.TransactionProcessors;

namespace WaAccount.Degiro.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDegiro(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DegiroOptions>(configuration.GetSection(DegiroOptions.SectionName));
        services.AddGoogleApi(configuration);
        services.AddNbpExchangeRateClient(configuration);
        services.AddDegiroDatabase(configuration);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetSalesQuery>());

        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddScoped<IYearSummaryWriter, YearSummaryWriter>();
        services.AddSingleton<IImportJobStore, ImportJobStore>();

        services.AddCsvProcessors();
        services.AddScoped<IDegiroAccessService, DegiroAccessService>();
        services.AddScoped<IRolesEnricher, DegiroAccessService>();

        return services;
    }

    public static IServiceProvider RunDegiro(this IServiceProvider serviceProvider) =>
        serviceProvider.MigrateIfEnabled(provider => provider.MigrateDegiroDatabase());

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
