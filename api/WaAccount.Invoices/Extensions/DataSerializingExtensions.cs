namespace WaAccount.Invoices.Extensions;

internal static class DataSerializingExtensions
{
    public static string ToAmountString(this double value)
    {
        var culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NumberGroupSeparator = " ";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        return value.ToString("#,0.00", culture);
    }

    public static string ToDateString(this DateTime date) => date.ToString("yyyy-MM-dd");
}
