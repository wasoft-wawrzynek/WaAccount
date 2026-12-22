using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Auth;
using WaAccount.Common.ExternalServices;
using WaAccount.Common.Time;
using WaAccount.LocalSeed.Seeders;

namespace WaAccount.LocalSeed.Scenarios;

/// <summary>
/// <c>test-user-id</c> with data in all four modules: Degiro from a synthetic CSV through the real import, Investments and Mortgage through their commands,
/// and an Invoices time log anchored to today in Warsaw (previous month complete, current month incomplete).
/// </summary>
public sealed class DefaultScenario(IConfiguration configuration, LocalDirectory localDirectory, TimeProvider timeProvider, ILogger<DefaultScenario> logger) : ISeedScenario
{
    public string Name => "default";

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<IMediator>();

        await sender.Publish(new UserAuthenticatedNotification(SeedUser.Id, SeedUser.Name, SeedUser.IdentityProvider), cancellationToken);

        var degiro = await DegiroSeeder.SeedAsync(sender, cancellationToken);
        logger.LogInformation("Degiro: {Imported} transactions imported, {Lots} purchase lots, {Allocations} lot allocations.", degiro.TransactionsImported, degiro.PurchaseLotsCreated, degiro.LotAllocationsCreated);

        var investments = await InvestmentsSeeder.SeedAsync(sender, scope.ServiceProvider, cancellationToken);
        logger.LogInformation("Investments: {Accounts} accounts, {Operations} operations.", investments.Accounts, investments.Operations);

        var mortgageId = await MortgageSeeder.SeedAsync(sender, scope.ServiceProvider, cancellationToken);
        logger.LogInformation("Mortgage: mortgage {MortgageId} with an alternative scenario.", mortgageId);

        var fixture = await TimeLogFixture.WriteAsync(localDirectory, configuration["Invoices:SpreadsheetId"]!, WarsawTime.Today(timeProvider), filled: true, cancellationToken);
        logger.LogInformation("Invoices: time log fixture written to {Path}.", fixture);
    }
}
