using FluentAssertions;
using Microsoft.Extensions.Options;
using WaAccount.Common.ExternalServices;
using WaAccount.Common.Fakes;
using WaAccount.Degiro.Configuration;
using WaAccount.Degiro.Dto;
using WaAccount.Degiro.Services.Export;

namespace WaAccount.Degiro.Tests.Fakes;

public sealed class FakeYearSummaryExportTests : IDisposable
{
    private readonly LocalDirectory _local = new(Path.Combine(Path.GetTempPath(), "waaccount-tests", Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
        if (Directory.Exists(_local.Root))
        {
            Directory.Delete(_local.Root, recursive: true);
        }
    }

    [Fact]
    public async Task WriteAsync_OnFakes_WritesFiveTabsToOutbox()
    {
        var sheets = new FakeGoogleSheetService(_local);
        var options = Options.Create(new DegiroOptions { ConnectionString = "unused", BaseFolderId = "base", PitExportPathFormat = "/{year}/Degiro/Degiro_rozliczenie_{year}" });
        var writer = new YearSummaryWriter(options, new FakeGoogleDriveService(_local), sheets);
        var data = new YearSummaryData(2025, [new PitYearSummary { Year = 2025 }], [], [new Dividend { TransactionDate = new DateTime(2025, 3, 1), CurrencyCode = "USD", Amount = 10m }], []);

        var spreadsheetId = await writer.WriteAsync(data, CancellationToken.None);

        var tabs = await sheets.GetSheetTabsAsync(spreadsheetId);
        tabs.Select(tab => tab.Title).Should().Equal("Sprzedaże", "Dywidendy", "Opłaty", "Straty z lat ubiegłych", "Rozliczenie PIT-38");
        var written = Directory.GetFiles(Path.Combine(_local.Outbox, "sheets", LocalDirectory.SafeSegment(spreadsheetId)), "*.json").Select(Path.GetFileNameWithoutExtension);
        written.Should().Contain(["Sprzedaże", "Dywidendy", "Opłaty", "Straty z lat ubiegłych", "Rozliczenie PIT-38"]);
    }
}
