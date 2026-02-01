using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WaAccount.Api.Auth;
using WaAccount.Investments.Extensions;
using WaAccount.Invoices.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Application Insights isn't enabled by default. See https://aka.ms/AAt8mw4.
// builder.Services
//     .AddApplicationInsightsTelemetryWorkerService()
//     .ConfigureFunctionsApplicationInsights();

builder.UseMiddleware<SwaAuthenticationMiddleware>();
builder.Services.AddScoped<UserContext>();

builder.Services.AddInvoices(builder.Configuration);
builder.Services.AddInvestments();

builder.Build().Run();
