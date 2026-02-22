using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Database.Extensions;
using WaAccount.Degiro.Services;
using WaAccount.Degiro.Services.TransactionProcessors;

namespace WaAccount.Degiro.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDegiro(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DegiroOptions>(configuration.GetSection(DegiroOptions.SectionName));
        services.AddDegiroDatabase(configuration);

        services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>();
        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<ISalesService, SalesService>();
        services.AddScoped<IDividendService, DividendService>();
        services.AddScoped<IFeeService, FeeService>();
        services.AddScoped<IDegiroYearExportService, DegiroYearExportService>();
        services.AddScoped<IDegiroYearExcelExportService, DegiroYearExcelExportService>();

        services.AddCsvProcessors();

        return services;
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
