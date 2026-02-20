using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Api.Extensions;
using WaAccount.Degiro.Extensions;
using WaAccount.Investments.Extensions;
using WaAccount.Invoices.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Application Insights isn't enabled by default. See https://aka.ms/AAt8mw4.
// builder.Services
//     .AddApplicationInsightsTelemetryWorkerService()
//     .ConfigureFunctionsApplicationInsights();

builder.AddAuthentication();

//builder.Services.AddInvoices(builder.Configuration);
builder.Services.AddInvestments();
builder.Services.AddDegiro(builder.Configuration);

builder.Build().Run();
