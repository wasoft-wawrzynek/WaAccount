using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaAccount.Common.ExternalServices;
using WaAccount.LocalSeed.Scenarios;

namespace WaAccount.Investments.Tests.Unit;

public sealed class SeedScenarioClockTests : IDisposable
{
    private const string SpreadsheetId = "seed-clock-test";
    private readonly LocalDirectory _local = new(Path.Combine(Path.GetTempPath(), "waaccount-tests", Guid.NewGuid().ToString("N")));

    [Fact]
    public async Task Empty_scenario_anchors_the_time_log_to_today_in_Warsaw_not_the_machine_time_zone()
    {
        // 23:30 UTC on New Year's Eve is already 00:30 on 1 January in Warsaw.
        var tabs = await SeedEmptyScenarioAsync(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero));

        tabs.Should().HaveCount(2, "the Warsaw date is 2027-01-01, so the time log needs the previous month's 2026 tab and the current 2027 tab");
        tabs.Last().Should().Contain("2027");
    }

    public void Dispose()
    {
        if (Directory.Exists(_local.Root))
        {
            Directory.Delete(_local.Root, recursive: true);
        }
    }

    private async Task<IReadOnlyList<string>> SeedEmptyScenarioAsync(DateTimeOffset utcNow)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Invoices:SpreadsheetId"] = SpreadsheetId }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(_local);
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(utcNow));
        services.AddSeedScenarios();
        await using var provider = services.BuildServiceProvider();

        var scenario = provider.GetServices<ISeedScenario>().Single(s => s.Name == "empty");
        await scenario.SeedAsync(provider, CancellationToken.None);

        var json = await File.ReadAllTextAsync(Path.Combine(_local.Fixtures, "sheets", $"{SpreadsheetId}.json"));
        return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!.Keys.Order(StringComparer.Ordinal).ToList();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
