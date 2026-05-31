using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Auth;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using Resend;
using WaAccount.Invoices.Commands;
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
        services.Configure<GoogleApiOptions>(configuration.GetSection(GoogleApiOptions.SectionName));

        var invoicesOptions = configuration.GetSection(InvoicesOptions.SectionName).Get<InvoicesOptions>();
        var googleApiOptions = configuration.GetSection(GoogleApiOptions.SectionName).Get<GoogleApiOptions>();

        services.AddResend(invoicesOptions);
        services.AddGoogleApi(googleApiOptions);
        services.AddQuestPdf();

        services.AddScoped<IFileGenerator, FileGenerator>();
        services.AddScoped<IInvoiceDataProvider, LogSheetReader>();
        services.AddScoped<IInvoiceDeliveryService, InvoiceDeliveryService>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<ProcessInvoiceCommand>());
        services.AddScoped<InvoicesAccessService>();
        services.AddScoped<IInvoicesAccessService>(sp => sp.GetRequiredService<InvoicesAccessService>());
        services.AddScoped<IRolesEnricher>(sp => sp.GetRequiredService<InvoicesAccessService>());

        return services;
    }

    private static IServiceCollection AddResend(this IServiceCollection services, InvoicesOptions? options)
    {
        var resendConfig = options?.Resend;
        if (string.IsNullOrEmpty(resendConfig?.ApiKey))
        {
            throw new InvalidOperationException("Resend configuration is missing or incomplete. Please provide a valid API key.");
        }

        services.AddOptions();
        services.AddHttpClient<ResendClient>();
        services.Configure<ResendClientOptions>(o => o.ApiToken = resendConfig.ApiKey);
        services.AddTransient<IResend, ResendClient>();
        services.AddScoped<IEmailService, ResendEmailService>();

        return services;
    }

    private static IServiceCollection AddGoogleApi(this IServiceCollection services, GoogleApiOptions? options)
    {
        var googleApiConfig = options;

        services.AddScoped<IGoogleCredentialFactory>(provider =>
        {
            var loggerFactory = provider.GetRequiredService<ILoggerFactory>();

            if (googleApiConfig != null &&
                !string.IsNullOrWhiteSpace(googleApiConfig.ClientId) &&
                !string.IsNullOrWhiteSpace(googleApiConfig.ClientSecret) &&
                !string.IsNullOrWhiteSpace(googleApiConfig.RefreshToken))
            {
                var logger = loggerFactory.CreateLogger<OAuthCredentialFactory>();
                return new OAuthCredentialFactory(logger, googleApiConfig);
            }

            throw new InvalidOperationException(
                "Google Api authentication configuration is missing. Please configure GoogleApi with ClientId, ClientSecret and RefreshToken.");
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