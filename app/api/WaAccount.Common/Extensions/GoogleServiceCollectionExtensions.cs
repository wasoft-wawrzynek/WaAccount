using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WaAccount.Common.ExternalServices;
using WaAccount.Common.Fakes;
using WaAccount.Common.Google;

namespace WaAccount.Common.Extensions;

public static class GoogleServiceCollectionExtensions
{
    /// <summary>
    /// Registers the module-agnostic Google Drive and Sheets services, configured from the <c>GoogleApi</c> section, or local fakes when <c>ExternalServices:Google:UseFake</c> is set. Safe to call from several modules.
    /// </summary>
    public static IServiceCollection AddGoogleApi(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IGoogleDriveService)))
        {
            return services;
        }

        if (ExternalServicesOptions.From(configuration).Google.UseFake)
        {
            services.AddLocalDirectory();
            services.AddScoped<IGoogleDriveService, FakeGoogleDriveService>();
            services.AddScoped<IGoogleSheetService, FakeGoogleSheetService>();
            return services;
        }

        services.Configure<GoogleApiOptions>(configuration.GetSection(GoogleApiOptions.SectionName));

        services.AddScoped<IGoogleCredentialFactory>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<GoogleApiOptions>>().Value;
            if (string.IsNullOrWhiteSpace(options.ClientId) || string.IsNullOrWhiteSpace(options.ClientSecret) || string.IsNullOrWhiteSpace(options.RefreshToken))
            {
                throw new InvalidOperationException("Google Api authentication configuration is missing. Please configure GoogleApi with ClientId, ClientSecret and RefreshToken.");
            }

            return new OAuthCredentialFactory(provider.GetRequiredService<ILogger<OAuthCredentialFactory>>(), options);
        });

        services.AddScoped<IGoogleServiceFactory, GoogleServiceFactory>();
        services.AddScoped<IGoogleDriveService, GoogleDriveService>();
        services.AddScoped<IGoogleSheetService, GoogleSheetService>();

        return services;
    }
}
