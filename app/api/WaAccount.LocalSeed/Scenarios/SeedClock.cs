namespace WaAccount.LocalSeed.Scenarios;

/// <summary>
/// The seed's notion of "today": the calendar date in Warsaw, where the app's user lives, whatever the machine's time zone (UTC in cloud sessions and CI).
/// </summary>
public static class SeedClock
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    public static DateOnly WarsawToday(TimeProvider timeProvider) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Warsaw).DateTime);
}
