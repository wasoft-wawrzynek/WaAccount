using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Api.Extensions;
using WaAccount.Degiro.Extensions;
using WaAccount.Invoices.Extensions;
using WaAccount.Mortgage.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Application Insights isn't enabled by default. See https://aka.ms/AAt8mw4.
// builder.Services
//     .AddApplicationInsightsTelemetryWorkerService()
//     .ConfigureFunctionsApplicationInsights();

builder.AddAuthentication(builder.Configuration);

builder.Services.AddInvoices(builder.Configuration);
builder.Services.AddDegiro(builder.Configuration);
builder.Services.AddMortgage(builder.Configuration);

var host = builder.Build();
host.Services.RunDegiro();
host.Services.RunMortgage();
host.Run();
