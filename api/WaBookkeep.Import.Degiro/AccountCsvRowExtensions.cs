using System.Globalization;

namespace WaBookkeep.Import.Degiro;

internal static class AccountCsvRowExtensions
{
    public static bool IsPurchase(this AccountCsvRow row, string descriptionPrefix) => row.Description.StartsWith(descriptionPrefix);

    public static bool IsSale(this AccountCsvRow row, string descriptionPrefix) => row.Description.StartsWith(descriptionPrefix);

    public static decimal GetTradeUnitPrice(this AccountCsvRow row, CultureInfo culture) => decimal.Parse(row.Description.Split("@").ElementAt(1).Split(" ").First(), culture);

    public static int GetTradeCount(this AccountCsvRow row) => int.Parse(row.Description.Split(' ').ElementAt(1));
}