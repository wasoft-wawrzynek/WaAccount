using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Currency;

namespace WaAccount.Common.Extensions;

public static class CurrencyServiceCollectionExtensions
{
    public static IServiceCollection AddNbpExchangeRateClient(this IServiceCollection services)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(INbpExchangeRateClient)))
        {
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