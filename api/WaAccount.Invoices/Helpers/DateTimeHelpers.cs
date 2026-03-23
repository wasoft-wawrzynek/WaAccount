namespace WaAccount.Invoices.Helpers;

internal static class DateTimeHelpers
{
    public static DateOnly GetLastBusinessDayOfMonth(int year, int month)
    {
        var lastDayOfMonth = new DateOnly(month == 12 ? year + 1 : year, month == 12 ? 1 : month + 1, 1).AddDays(-1);

        while (lastDayOfMonth.DayOfWeek == DayOfWeek.Saturday || lastDayOfMonth.DayOfWeek == DayOfWeek.Sunday)
        {
            lastDayOfMonth = lastDayOfMonth.AddDays(-1);
        }

        return lastDayOfMonth;
    }
}
