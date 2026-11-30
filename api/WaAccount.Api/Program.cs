using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Api.Extensions;
using WaAccount.Degiro.Extensions;
using WaAccount.Invoices.Extensions;
using WaAccount.Investments.Extensions;
using WaAccount.Mortgage.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder
    .AddAuthentication(builder.Configuration)
    .AddExceptionHandling()
    .AddRequestValidation();

builder.Services
    .AddInvoices(builder.Configuration)
    .AddDegiro(builder.Configuration)
    .AddInvestments(builder.Configuration)
    .AddMortgage(builder.Configuration);

var host = builder.Build();
host.Services
    .RunDegiro()
    .RunInvestments()
    .RunMortgage();
host.Run();
