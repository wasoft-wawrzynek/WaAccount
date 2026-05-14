using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;
using WaAccount.Common.Extensions;
using WaAccount.Invoices.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctions(useScheduled: true, useHttp: false);

builder.Services.AddInvoices(builder.Configuration);

builder.Build().Run();
