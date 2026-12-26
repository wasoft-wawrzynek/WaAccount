using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Common.Extensions;
using WaAccount.Investments.Configuration;
using WaAccount.Investments.Database.Extensions;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;
using WaAccount.Investments.Validators;

namespace WaAccount.Investments.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvestments(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<InvestmentsOptions>(configuration.GetSection(InvestmentsOptions.SectionName));
        services.AddNbpExchangeRateClient(configuration);
        services.AddInvestmentsDatabase(configuration);
        services.AddValidatorsFromAssemblyContaining<CreateAccountRequestValidator>();
        services.AddScoped<IAccountBalancePlnValuationService, AccountBalancePlnValuationService>();
        services.AddScoped<IYearlyInterestAccrualService, YearlyInterestAccrualService>();
        services.AddScoped<IRolesEnricher, InvestmentsRolesEnricher>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetInvestmentsSummaryQuery>());

        return services;
    }

    public static IServiceProvider RunInvestments(this IServiceProvider serviceProvider) =>
        serviceProvider.MigrateIfEnabled(provider => provider.MigrateInvestmentsDatabase());
}
