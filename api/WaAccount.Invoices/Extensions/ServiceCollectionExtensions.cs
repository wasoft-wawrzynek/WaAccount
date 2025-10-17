using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SendGrid.Extensions.DependencyInjection;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Storage;

namespace WaAccount.Invoices.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvoices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure Invoices options
        services.Configure<InvoicesOptions>(configuration.GetSection(InvoicesOptions.SectionName));
        var invoicesOptions = configuration.GetSection(InvoicesOptions.SectionName).Get<InvoicesOptions>();

        // Configure SendGrid
        if (string.IsNullOrEmpty(invoicesOptions?.SendGrid?.ApiKey))
        {
            throw new InvalidOperationException("SendGrid API key is not configured. Please set the Invoices:SendGrid:ApiKey configuration value.");
        }

        services.AddSendGrid(options => options.ApiKey = invoicesOptions.SendGrid.ApiKey);

        // Register services
        services.AddScoped<IFileGenerator, FileGenerator>();
        services.AddScoped<IEmailService, SendGridEmailService>();
        services.AddScoped<ICloudStorageService, GoogleDriveStorageService>();
        services.AddScoped<IInvoiceService, InvoiceService>();

        return services;
    }
}