using System.Globalization;
using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Helpers;

internal static class StringFormatHelpers
{
    public static DateTime InvoiceDate(int year, int month) => new DateTime(year, month, 1).AddMonths(1).AddDays(-1);

    public static DateTime PaymentDate(int year, int month) => new DateTime(year, month, 14).AddMonths(1);

    public static bool TryParseNumber(string? input, out double value)
    {
        value = 0d;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        var s = input.Trim()
            .Replace('\u00A0', ' ')
            .Replace('\u202F', ' ')
            .Trim();

        s = s.Replace(" ", "");

        int lastComma = s.LastIndexOf(',');
        int lastDot = s.LastIndexOf('.');

        if (lastComma > lastDot)
        {
            s = s.Replace(".", "").Replace(",", ".");
        }
        else if (lastDot > lastComma)
        {
            s = s.Replace(",", "");
        }

        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryParsePercent(string? input, out double value)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            value = 0d;
            return false;
        }

        var s = input.Trim();

        // Remove trailing % if present
        if (s.EndsWith("%", StringComparison.Ordinal))
        {
            s = s[..^1].Trim();
        }

        if(!TryParseNumber(s, out double number))
        {
            value = 0d;
            return false;
        }

        value = number / 100;
        return true;
    }

    public static bool TryParsePln(string? amountString, out Amount amount)
    {
        amount = new Amount(0d);

        if (string.IsNullOrWhiteSpace(amountString))
            return false;

        var s = amountString.Replace("zł", "", StringComparison.OrdinalIgnoreCase);

        if (!TryParseNumber(s, out var net))
            return false;

        amount = new Amount(net);
        return true;
    }
}