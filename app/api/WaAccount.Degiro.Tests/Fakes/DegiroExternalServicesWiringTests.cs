using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Currency;
using WaAccount.Common.Fakes;
using WaAccount.Common.Google;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Extensions;

namespace WaAccount.Degiro.Tests.Fakes;

public class DegiroExternalServicesWiringTests
{
    private static readonly Dictionary<string, string?> DegiroSettings = new()
    {
        ["Degiro:ConnectionString"] = "Host=localhost;Database=unused",
        ["Degiro:BaseFolderId"] = "base",
        ["Degiro:PitExportPathFormat"] = "/{year}/Degiro/Summary"
    };

    [Fact]
    public void AddDegiro_WithFakeGoogleAndNbp_UsesFakesAndResolvesExport()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>(DegiroSettings)
        {
            ["ExternalServices:Google:UseFake"] = "true",
            ["ExternalServices:Nbp:UseFake"] = "true"
        });
        using var scope = provider.CreateScope();

        var resolve = () => scope.ServiceProvider.GetRequiredService<IRequestHandler<ExportYearSummaryCommand, YearExportResult>>();

        resolve.Should().NotThrow();
        scope.ServiceProvider.GetRequiredService<IGoogleDriveService>().Should().BeOfType<FakeGoogleDriveService>();
        scope.ServiceProvider.GetRequiredService<IGoogleSheetService>().Should().BeOfType<FakeGoogleSheetService>();
        scope.ServiceProvider.GetRequiredService<INbpExchangeRateClient>().Should().BeOfType<FakeNbpExchangeRateClient>();
    }

    [Fact]
    public void AddDegiro_WithoutSwitches_UsesRealServices()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>(DegiroSettings)
        {
            ["GoogleApi:ClientId"] = "client",
            ["GoogleApi:ClientSecret"] = "secret",
            ["GoogleApi:RefreshToken"] = "token"
        });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IGoogleDriveService>().Should().BeOfType<GoogleDriveService>();
        scope.ServiceProvider.GetRequiredService<INbpExchangeRateClient>().Should().BeOfType<NbpExchangeRateClient>();
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddDegiro(configuration);
        return services.BuildServiceProvider();
    }
}
