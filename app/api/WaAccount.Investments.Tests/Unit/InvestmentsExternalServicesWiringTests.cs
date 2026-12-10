using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Currency;
using WaAccount.Common.Fakes;
using WaAccount.Investments.Extensions;

namespace WaAccount.Investments.Tests.Unit;

public class InvestmentsExternalServicesWiringTests
{
    [Theory]
    [InlineData("true", typeof(FakeNbpExchangeRateClient))]
    [InlineData(null, typeof(NbpExchangeRateClient))]
    public void AddInvestments_NbpSwitch_SelectsClient(string? useFake, Type expected)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Investments:ConnectionString"] = "Host=localhost;Database=unused",
            ["ExternalServices:Nbp:UseFake"] = useFake
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInvestments(configuration);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<INbpExchangeRateClient>().Should().BeOfType(expected);
    }
}
