using MediatR;
using WaAccount.Degiro.Commands;
using WaAccount.Degiro.Dto;

namespace WaAccount.LocalSeed.Seeders;

/// <summary>
/// Imports a synthetic Degiro account statement through the module's real CSV import, so lots, allocations and rates are derived as in production.
/// </summary>
public static class DegiroSeeder
{
    private const string CsvResource = "WaAccount.LocalSeed.Resources.degiro-default.csv";

    public static async Task<ImportResult> SeedAsync(ISender sender, CancellationToken cancellationToken)
    {
        await using var csv = typeof(DegiroSeeder).Assembly.GetManifestResourceStream(CsvResource)
            ?? throw new InvalidOperationException($"Embedded resource {CsvResource} is missing.");

        var result = await sender.Send(new ImportFromCsvCommand(SeedUser.Id, SeedUser.Name, SeedUser.IdentityProvider, csv), cancellationToken);
        if (result.Errors.Count > 0 || result.Warnings.Count > 0)
        {
            throw new InvalidOperationException($"Degiro seed import was not clean:{Environment.NewLine}{string.Join(Environment.NewLine, result.Errors.Concat(result.Warnings))}");
        }

        return result;
    }
}
