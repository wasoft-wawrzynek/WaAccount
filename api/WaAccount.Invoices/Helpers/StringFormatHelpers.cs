using System.Globalization;
using WaAccount.Invoices.Domain;

namespace WaAccount.Invoices.Helpers;

internal static class StringFormatHelpers
{
    public static DateTime InvoiceDate(int year, int month) => new DateTime(year, month, 1).AddMonths(1).AddDays(-1);

    public static DateTime PaymentDate(int year, int month) => new DateTime(year, month, 14).AddMonths(1);

    public static bool TryParseNumber(string? input, out double value)
    {
        // Try current culture first (handles comma or dot depending on system)
        if (double.TryParse(input, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value))
        {
            return true;
        }

        // Try a culture with comma decimal separator explicitly
        var pl = CultureInfo.GetCultureInfo("pl-PL");
        if (double.TryParse(input, NumberStyles.Float | NumberStyles.AllowThousands, pl, out value))
        {
            return true;
        }

        // Fallback to invariant (dot decimal)
        if (double.TryParse(input, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        value = 0d;
        return false;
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

    public static bool TryParsePln(string amountString, out Amount amount)
    {
        amount = new Amount(0d);
        
        if (string.IsNullOrWhiteSpace(amountString))
            return false;

        // Remove currency symbol and normalize spaces
        var s = amountString.Trim()
            .Replace("zł", "", StringComparison.OrdinalIgnoreCase)
            .Replace('\u00A0', ' ')   // non-breaking space
            .Replace('\u202F', ' ')   // narrow no-break space
            .Trim();

        // Remove all spaces (used as thousands separators)
        s = s.Replace(" ", "");

        // Determine decimal separator: the rightmost comma or dot
        int lastComma = s.LastIndexOf(',');
        int lastDot = s.LastIndexOf('.');
        
        // Normalize to use dot as decimal separator
        if (lastComma > lastDot)
        {
            // Comma is decimal separator, dots are thousands separators
            s = s.Replace(".", "").Replace(",", ".");
        }
        else if (lastDot > lastComma)
        {
            // Dot is decimal separator, commas are thousands separators
            s = s.Replace(",", "");
        }
        // If both are -1 or equal, no replacement needed

        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var net))
        {
            amount = new Amount(net);
            return true;
        }

        return false;
    }
}