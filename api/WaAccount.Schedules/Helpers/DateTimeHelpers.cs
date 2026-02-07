namespace WaAccount.Schedules.Helpers;

internal static class DateTimeHelpers
{
    public static DateOnly GetLastBusinessDayOfMonth(int year, int month)
    {
        var lastDayOfMonth = new DateOnly(year, month + 1, 1).AddDays(-1);

        while (lastDayOfMonth.DayOfWeek == DayOfWeek.Saturday || lastDayOfMonth.DayOfWeek == DayOfWeek.Sunday)
        {
            lastDayOfMonth = lastDayOfMonth.AddDays(-1);
        }

        return lastDayOfMonth;
    }
}
