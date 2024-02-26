using System.Globalization;

namespace WaBookkeep.Import.Degiro;

internal static class AccountCsvRowExtensions
{
    public static bool IsPurchase(this AccountCsvRow row, DegiroImportConfig config) => row.Description.StartsWith(config.PurchasePrefix);

    public static bool IsSale(this AccountCsvRow row, DegiroImportConfig config) => row.Description.StartsWith(config.SalePrefix);

    public static bool IsDividend(this AccountCsvRow row, DegiroImportConfig config) => row.Description.StartsWith(config.DividendPrefix);

    public static bool IsFee(this AccountCsvRow row, DegiroImportConfig config) => row.Description.StartsWith(config.FeePrefix);

    public static decimal GetTradeUnitPrice(this AccountCsvRow row, CultureInfo culture) => decimal.Parse(row.Description.Split("@").ElementAt(1).Split(" ").First(), culture);

    public static int GetTradeCount(this AccountCsvRow row) => int.Parse(row.Description.Split(' ').ElementAt(1));
}