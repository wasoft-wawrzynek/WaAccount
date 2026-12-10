using System.Globalization;
using System.Text.RegularExpressions;

namespace WaAccount.Degiro.Services.TransactionProcessors;

internal static class TradeDetailsParser
{
    private static readonly Regex QuantityRegex = new(@"(?<quantity>-?\d+(?:[\.,]\d+)?)\s+.*?@", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PriceRegex = new(@"@\s*(?:(?<currencyBefore>[A-Za-z]{3})\s*)?(?<price>-?\d[\d\s\.,']*)(?:\s*(?<currencyAfter>[A-Za-z]{3}))?", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    internal sealed record TradeDetails(decimal Quantity, decimal PricePerUnit, string PriceCurrencyCode);

    internal static TradeDetails? Parse(string description, string fallbackCurrencyCode)
    {
        var quantity = ParseQuantity(description);
        if (!quantity.HasValue)
        {
            return null;
        }

        var priceMatch = PriceRegex.Match(description);
        if (!priceMatch.Success)
        {
            return null;
        }

        var price = ParseNumber(priceMatch.Groups["price"].Value);
        if (!price.HasValue)
        {
            return null;
        }

        var currencyFromDescription = priceMatch.Groups["currencyBefore"].Value;
        if (string.IsNullOrWhiteSpace(currencyFromDescription))
        {
            currencyFromDescription = priceMatch.Groups["currencyAfter"].Value;
        }

        var priceCurrencyCode = string.IsNullOrWhiteSpace(currencyFromDescription)
            ? fallbackCurrencyCode.Trim().ToUpperInvariant()
            : currencyFromDescription.Trim().ToUpperInvariant();

        return new TradeDetails(quantity.Value, price.Value, priceCurrencyCode);
    }

    internal static decimal NormalizePricePerUnitForTransactionCurrency(decimal rawPricePerUnit, string priceCurrencyCode, string transactionCurrencyCode)
    {
        var normalizedPriceCurrency = priceCurrencyCode.Trim().ToUpperInvariant();
        var normalizedTransactionCurrency = transactionCurrencyCode.Trim().ToUpperInvariant();

        if (normalizedPriceCurrency == normalizedTransactionCurrency)
        {
            return rawPricePerUnit;
        }

        if (normalizedPriceCurrency == "GBX" && normalizedTransactionCurrency == "GBP")
        {
            return rawPricePerUnit / 100m;
        }

        if (normalizedPriceCurrency == "GBP" && normalizedTransactionCurrency == "GBX")
        {
            return rawPricePerUnit * 100m;
        }

        return rawPricePerUnit;
    }

    private static decimal? ParseQuantity(string description)
    {
        var quantityMatch = QuantityRegex.Match(description);
        if (!quantityMatch.Success)
        {
            return null;
        }

        return ParseNumber(quantityMatch.Groups["quantity"].Value);
    }

    private static decimal? ParseNumber(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        var sanitized = rawValue
            .Replace(" ", string.Empty)
            .Replace("\u00A0", string.Empty)
            .Replace("\u202F", string.Empty)
            .Replace("'", string.Empty)
            .Trim();

        if (string.IsNullOrWhiteSpace(sanitized))
        {
            return null;
        }

        var lastComma = sanitized.LastIndexOf(',');
        var lastDot = sanitized.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            var decimalSeparator = lastComma > lastDot ? ',' : '.';
            sanitized = NormalizeWithKnownDecimalSeparator(sanitized, decimalSeparator);
        }
        else if (lastComma >= 0)
        {
            sanitized = NormalizeSingleSeparator(sanitized, ',');
        }
        else if (lastDot >= 0)
        {
            sanitized = NormalizeSingleSeparator(sanitized, '.');
        }

        if (decimal.TryParse(sanitized, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        return null;
    }

    private static string NormalizeWithKnownDecimalSeparator(string value, char decimalSeparator)
    {
        var thousandSeparator = decimalSeparator == ',' ? "." : ",";
        return value.Replace(thousandSeparator, string.Empty).Replace(decimalSeparator, '.');
    }

    private static string NormalizeSingleSeparator(string value, char separator)
    {
        var parts = value.Split(separator);
        if (parts.Length <= 1)
        {
            return value;
        }

        var shouldTreatAsThousands = parts.Length > 2
            && parts.All(part => part.Length > 0)
            && parts.Skip(1).All(part => part.Length == 3);

        if (shouldTreatAsThousands)
        {
            return string.Concat(parts);
        }

        return value.Replace(separator, '.');
    }
}
