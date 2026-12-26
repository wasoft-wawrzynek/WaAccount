namespace WaAccount.Mortgage.Extensions;

internal static class DateTimeExtensions
{
    public static DateTime Normalize(this DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
}
