using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Currency;
using WaAccount.Common.ExternalServices;
using WaAccount.Common.Fakes;

namespace WaAccount.Common.Extensions;

public static class CurrencyServiceCollectionExtensions
{
    /// <summary>
    /// Registers the NBP exchange rate client, or the deterministic fake when <c>ExternalServices:Nbp:UseFake</c> is set. Safe to call from several modules.
    /// </summary>
    public static IServiceCollection AddNbpExchangeRateClient(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(INbpExchangeRateClient)))
        {
            return services;
        }

        if (ExternalServicesOptions.From(configuration).Nbp.UseFake)
        {
            services.AddSingleton<INbpExchangeRateClient, FakeNbpExchangeRateClient>();
            return services;
        }

        services.AddMemoryCache();
        services.AddHttpClient<INbpExchangeRateClient, NbpExchangeRateClient>(httpClient =>
        {
            httpClient.BaseAddress = new Uri(NbpExchangeRateClient.BaseUrl);
            if (httpClient.DefaultRequestHeaders.Accept.All(header => header.MediaType != "application/json"))
            {
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            }
        });

        return services;
    }
}