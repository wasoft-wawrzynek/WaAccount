using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using SendGrid.Extensions.DependencyInjection;
using WaAccount.Invoices.Configuration;
using WaAccount.Invoices.Services;
using WaAccount.Invoices.Services.Email;
using WaAccount.Invoices.Services.Google;
using WaAccount.Invoices.Services.Google.Drive;
using WaAccount.Invoices.Services.Google.Sheet;

namespace WaAccount.Invoices.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvoices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<InvoicesOptions>(configuration.GetSection(InvoicesOptions.SectionName));
        var invoicesOptions = configuration.GetSection(InvoicesOptions.SectionName).Get<InvoicesOptions>();

        services.AddSendGrid(invoicesOptions);
        services.AddGoogleApi(invoicesOptions);
        services.AddQuestPdf();

        services.AddScoped<IFileGenerator, FileGenerator>();
        services.AddScoped<IInvoiceDataProvider, LogSheetReader>();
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

    private static IServiceCollection AddGoogleApi(this IServiceCollection services, InvoicesOptions? options)
    {
        var googleApiConfig = options?.GoogleApi;

        services.AddScoped<IGoogleCredentialFactory>(provider =>
        {
            var loggerFactory = provider.GetRequiredService<ILoggerFactory>();

            if (googleApiConfig?.OAuth != null)
            {
                var logger = loggerFactory.CreateLogger<OAuthCredentialFactory>();
                return new OAuthCredentialFactory(logger, googleApiConfig.OAuth);
            }

            if (googleApiConfig?.ServiceAccountJson != null)
            {
                var logger = loggerFactory.CreateLogger<ServiceAccountJsonCredentialFactory>();
                return new ServiceAccountJsonCredentialFactory(logger, googleApiConfig.ServiceAccountJson);
            }

            if (googleApiConfig?.ServiceAccountFile != null)
            {
                var logger = loggerFactory.CreateLogger<ServiceAccountFileCredentialFactory>();
                return new ServiceAccountFileCredentialFactory(logger, googleApiConfig.ServiceAccountFile);
            }

            throw new InvalidOperationException(
                "No valid Google Api authentication configured. Please configure one of: " +
                "OAuth (ClientId, ClientSecret, RefreshToken), " +
                "ServiceAccountJson (KeyJson), or " +
                "ServiceAccountFile (KeyPath).");
        });

        services.AddScoped<IGoogleServiceFactory, GoogleServiceFactory>();
        services.AddScoped<IGoogleDriveService, GoogleDriveService>();
        services.AddScoped<IGoogleSheetService, GoogleSheetService>();

        return services;
    }

    private static IServiceCollection AddQuestPdf(this IServiceCollection services)
    {
        try
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseEnvironmentFonts = false;

            var fontsDir = Path.Combine(AppContext.BaseDirectory, "Resources", "Fonts");

            using (var juraStream = File.OpenRead(Path.Combine(fontsDir, "Jura.ttf")))
            {
                FontManager.RegisterFontWithCustomName("Jura", juraStream);
            }

            using (var interItalicStream = File.OpenRead(Path.Combine(fontsDir, "Inter-Italic.ttf")))
            {
                FontManager.RegisterFontWithCustomName("Inter", interItalicStream);
            }

            Console.WriteLine("Fonts registered successfully via streams: Jura, Inter-Italic");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error registering fonts: {ex.Message}");
            throw;
        }

        return services;
    }
}