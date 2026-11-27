using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Auth;
using WaAccount.Common.Extensions;
using WaAccount.Investments.Configuration;
using WaAccount.Investments.Database.Extensions;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;
using WaAccount.Investments.Validators;

namespace WaAccount.Investments.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvestments(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<InvestmentsOptions>(configuration.GetSection(InvestmentsOptions.SectionName));
        services.AddNbpExchangeRateClient();
        services.AddInvestmentsDatabase(configuration);
        services.AddInvestmentValidators();
        services.AddScoped<IAccountBalancePlnValuationService, AccountBalancePlnValuationService>();
        services.AddScoped<IYearlyInterestAccrualService, YearlyInterestAccrualService>();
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

    private static IServiceCollection AddInvestmentValidators(this IServiceCollection services)
    {
        services.AddScoped<IValidator<ExternalFlowOperationRequest>, ExternalFlowOperationRequestValidator>();
        services.AddScoped<IValidator<TransferOperationRequest>, TransferOperationRequestValidator>();
        services.AddScoped<IValidator<IncomeCreditOperationRequest>, IncomeCreditOperationRequestValidator>();
        services.AddScoped<IValidator<LoanInterestAccrualOperationRequest>, LoanInterestAccrualOperationRequestValidator>();
        services.AddScoped<IValidator<MarketValuationAdjustmentOperationRequest>, MarketValuationAdjustmentOperationRequestValidator>();
        services.AddScoped<IValidator<CreateAccountRequest>, CreateAccountRequestValidator>();
        services.AddScoped<IValidator<UpdateAccountRequest>, UpdateAccountRequestValidator>();
        services.AddScoped<IValidator<CreateLoanRequest>, CreateLoanRequestValidator>();
        services.AddScoped<IValidator<UpdateLoanRequest>, UpdateLoanRequestValidator>();

        return services;
    }
}
