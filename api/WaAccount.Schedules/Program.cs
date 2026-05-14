using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;
using WaAccount.Common.Extensions;
using WaAccount.Degiro.Extensions;
using WaAccount.Invoices.Extensions;
using WaAccount.Mortgage.Extensions;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctions(useScheduled: true, useHttp: false);

builder.Services
	.AddInvoices(builder.Configuration)
	.AddDegiro(builder.Configuration)
	.AddMortgage(builder.Configuration);

var host = builder.Build();

host.Services
	.RunDegiro()
	.RunMortgage();

host.Run();
