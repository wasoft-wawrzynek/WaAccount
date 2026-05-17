using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Common.Extensions;
using WaAccount.Api.Extensions;
using WaAccount.Degiro.Extensions;
using WaAccount.Invoices.Extensions;
using WaAccount.Mortgage.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder
    .ConfigureFunctions(useScheduled: false, useHttp: true)
    .AddAuthentication(builder.Configuration)
    .AddExceptionHandling();

builder.Services
    .AddInvoices(builder.Configuration)
    .AddDegiro(builder.Configuration)
    .AddMortgage(builder.Configuration);

var host = builder.Build();
host.Services
    .RunDegiro()
    .RunMortgage();
host.Run();
