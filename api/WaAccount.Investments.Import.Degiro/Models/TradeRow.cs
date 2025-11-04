using System.Globalization;
using System.Text.RegularExpressions;

namespace WaAccount.Investments.Import.Degiro.Models;

internal record TradeRow(string? Comment, TradeAction Action, int Quantity, string ProductName, decimal UnitPrice, string Currency, string ProductCode)
{
    public static bool TryParse(string description, DegiroImportConfig config, out TradeRow trade)
    {
        description = description.Replace('\u00A0', ' ');

        var pattern = GetPattern(config);
        var regex = new Regex(pattern);

        var match = regex.Match(description);
        if (!match.Success)
        {
            trade = null;
            return false;
        }

        trade = new TradeRow(
            Comment: ParseComment(match),
            Action: ParseAction(match, config),
            Quantity: int.Parse(match.Groups[3].Value), 
            ProductName: match.Groups[4].Value,
            UnitPrice: decimal.Parse(match.Groups[5].Value, new CultureInfo(config.Culture)),
            Currency: match.Groups[10].Value,
            ProductCode: match.Groups[11].Value);

        return true;
    }

    private static string GetPattern(DegiroImportConfig config) => @"^(.*: )?(" + $"{config.PurchasePrefix}|{config.SalePrefix}" + @")* (\d+) (.*)@((\d*(\,|\.))?(\d+ )?(\d+)) ([A-Z]{3}) \((\w+)\)$";

    private static string? ParseComment(Match match) => match.Groups[1].Value?.Split(":")[0];

    private static TradeAction ParseAction(Match match, DegiroImportConfig config)
    {
        var actionString = match.Groups[2].Value;
        if (actionString == config.PurchasePrefix)
        {
            return TradeAction.Purchase;
        }
        if (actionString == config.SalePrefix)
        {
            return TradeAction.Sale;
        }

        throw new ArgumentException($"Unknown trade action: {actionString}");
    }
}
