namespace WaAccount.Common.Time;

/// <summary>
/// The app's calendar runs on Warsaw time, where its users live, whatever the machine's time zone (UTC in Azure, cloud sessions and CI).
/// </summary>
public static class WarsawTime
{
    public static TimeZoneInfo Zone { get; } = FindZone();

    public static DateTime Now(TimeProvider timeProvider) => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Zone).DateTime;

    public static DateOnly Today(TimeProvider timeProvider) => DateOnly.FromDateTime(Now(timeProvider));

    /// <summary>
    /// Converts a Warsaw wall-clock time to UTC.
    /// </summary>
    public static DateTime ToUtc(DateTime warsawTime) => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(warsawTime, DateTimeKind.Unspecified), Zone);

    private static TimeZoneInfo FindZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
        }
    }
}
