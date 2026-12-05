using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using Resend;
using WaAccount.Common.Auth;
using WaAccount.Common.Extensions;
using WaAccount.Common.ExternalServices;
using WaAccount.Invoices.Commands;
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

        if (ExternalServicesOptions.From(configuration).Email.UseFake)
        {
            services.AddLocalDirectory();
            services.AddScoped<IEmailService, FakeEmailService>();
        }
        else
        {
            services.AddResend(invoicesOptions);
        }

        services.AddGoogleApi(configuration);
        services.AddQuestPdf();

        services.AddScoped<IFileGenerator, FileGenerator>();
        services.AddScoped<IInvoiceStorage, InvoiceStorage>();
        services.AddScoped<IInvoiceDataProvider, LogSheetReader>();
        services.AddScoped<IInvoiceDeliveryService, InvoiceDeliveryService>();
        services.AddScoped<IHolidayFundCalculator, HolidayFundCalculator>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<ProcessInvoiceCommand>());

        services.AddScoped<IInvoicesAccessService, InvoicesAccessService>();
        services.AddScoped<IRolesEnricher, InvoicesAccessService>();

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