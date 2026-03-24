namespace WaAccount.Mortgage.Helpers;

internal static class MathHelper
{
    public static decimal Percentage(decimal part, decimal whole) => whole == 0 ? 0 : Math.Round(part / whole * 100m, 2);
}