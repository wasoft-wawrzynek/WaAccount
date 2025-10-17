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
        services.Configure<InvoicesOptions>(configuration.GetSection(InvoicesOptions.SectionName));
        var invoicesOptions = configuration.GetSection(InvoicesOptions.SectionName).Get<InvoicesOptions>();

        services.AddSendGrid(invoicesOptions);
        services.AddGoogleDrive(invoicesOptions);

        services.AddScoped<IFileGenerator, FileGenerator>();
        services.AddScoped<IInvoiceService, InvoiceService>();

        return services;
    }

    private static IServiceCollection AddSendGrid(this IServiceCollection services, InvoicesOptions? options)
    {
        var sendGridConfig = options?.SendGrid;
        if (string.IsNullOrEmpty(sendGridConfig?.ApiKey))
        {
            throw new InvalidOperationException("SendGrid configuration is missing or incomplete. Please provide a valid API key.");
        }

        services.AddSendGrid(options => options.ApiKey = sendGridConfig.ApiKey);

        services.AddScoped<IEmailService, SendGridEmailService>();

        return services;
    }

    private static IServiceCollection AddGoogleDrive(this IServiceCollection services, InvoicesOptions? options)
    {
        var googleDriveConfig = options?.GoogleDrive;
        
        services.AddScoped<IDriveServiceFactory>(provider =>
        {
            if (googleDriveConfig?.OAuth != null && 
                !string.IsNullOrEmpty(googleDriveConfig.OAuth.ClientId) &&
                !string.IsNullOrEmpty(googleDriveConfig.OAuth.ClientSecret) &&
                !string.IsNullOrEmpty(googleDriveConfig.OAuth.RefreshToken))
            {
                return provider.GetRequiredService<OAuthDriveServiceFactory>();
            }
            
            if (googleDriveConfig?.ServiceAccountJson != null && 
                !string.IsNullOrEmpty(googleDriveConfig.ServiceAccountJson.KeyJson))
            {
                return provider.GetRequiredService<ServiceAccountJsonDriveServiceFactory>();
            }
            
            if (googleDriveConfig?.ServiceAccountFile != null && 
                !string.IsNullOrEmpty(googleDriveConfig.ServiceAccountFile.KeyPath))
            {
                return provider.GetRequiredService<ServiceAccountFileDriveServiceFactory>();
            }
            
            throw new InvalidOperationException(
                "No valid Google Drive authentication configured. Please configure one of: " +
                "OAuth (ClientId, ClientSecret, RefreshToken), " +
                "ServiceAccountJson (KeyJson), or " +
                "ServiceAccountFile (KeyPath).");
        });

        // Register factory implementations
        services.AddScoped<OAuthDriveServiceFactory>();
        services.AddScoped<ServiceAccountJsonDriveServiceFactory>();
        services.AddScoped<ServiceAccountFileDriveServiceFactory>();

        services.AddScoped<ICloudStorageService, GoogleDriveStorageService>();

        return services;
    }
}