using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Common.Extensions;
using WaAccount.Investments.Configuration;
using WaAccount.Investments.Database.Extensions;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvestments(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<InvestmentsOptions>(configuration.GetSection(InvestmentsOptions.SectionName));
        services.AddNbpExchangeRateClient();
        services.AddInvestmentsDatabase(configuration);
        services.AddScoped<IInvestmentsLedgerService, InvestmentsLedgerService>();
        services.AddScoped<IAccountBalancePlnValuationService, AccountBalancePlnValuationService>();
        services.AddScoped<IYearlyInterestAccrualService, YearlyInterestAccrualService>();
        services.AddScoped<OperationWriteInfrastructure>();
        services.AddScoped<ExternalFlowOperationWriteService>();
        services.AddScoped<TransferOperationWriteService>();
        services.AddScoped<IncomeCreditOperationWriteService>();
        services.AddScoped<MarketValuationAdjustmentOperationWriteService>();
        services.AddScoped<LoanInterestAccrualOperationWriteService>();
        services.AddScoped<IRolesEnricher, InvestmentsRolesEnricher>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetInvestmentsSummaryQuery>());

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
