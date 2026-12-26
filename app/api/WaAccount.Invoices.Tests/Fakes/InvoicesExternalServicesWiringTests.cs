using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.Fakes;
using WaAccount.Common.Google;
using WaAccount.Invoices.Commands;
using WaAccount.Invoices.Domain;
using WaAccount.Invoices.Extensions;
using WaAccount.Invoices.Services.Email;

namespace WaAccount.Invoices.Tests.Fakes;

public class InvoicesExternalServicesWiringTests
{
    private static readonly Dictionary<string, string?> InvoicesSettings = new()
    {
        ["Invoices:RecipientEmail"] = "client@example.com",
        ["Invoices:RecipientName"] = "Client",
        ["Invoices:PurchaseNumber"] = "PO-1",
        ["Invoices:BaseFolderId"] = "base",
        ["Invoices:SpreadsheetId"] = "time-log"
    };

    [Fact]
    public void AddInvoices_WithFakeGoogleAndEmail_NeedsNoSecretsAndUsesFakes()
    {
        var settings = new Dictionary<string, string?>(InvoicesSettings)
        {
            ["ExternalServices:Google:UseFake"] = "true",
            ["ExternalServices:Email:UseFake"] = "true"
        };

        ServiceProvider? provider = null;
        var build = () => provider = BuildProvider(settings);

        build.Should().NotThrow();
        using var scope = provider!.CreateScope();
        scope.ServiceProvider.GetRequiredService<IGoogleDriveService>().Should().BeOfType<FakeGoogleDriveService>();
        scope.ServiceProvider.GetRequiredService<IGoogleSheetService>().Should().BeOfType<FakeGoogleSheetService>();
        scope.ServiceProvider.GetRequiredService<IEmailService>().Should().BeOfType<FakeEmailService>();
        scope.ServiceProvider.GetRequiredService<IRequestHandler<ProcessInvoiceCommand, ProcessInvoiceResult>>().Should().NotBeNull();
    }

    [Fact]
    public void AddInvoices_WithoutSwitches_UsesRealServices()
    {
        var settings = new Dictionary<string, string?>(InvoicesSettings)
        {
            ["Invoices:Resend:ApiKey"] = "re_test",
            ["GoogleApi:ClientId"] = "client",
            ["GoogleApi:ClientSecret"] = "secret",
            ["GoogleApi:RefreshToken"] = "token"
        };

        using var provider = BuildProvider(settings);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IGoogleDriveService>().Should().BeOfType<GoogleDriveService>();
        scope.ServiceProvider.GetRequiredService<IGoogleSheetService>().Should().BeOfType<GoogleSheetService>();
        scope.ServiceProvider.GetRequiredService<IEmailService>().Should().BeOfType<ResendEmailService>();
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInvoices(configuration);
        return services.BuildServiceProvider();
    }
}
