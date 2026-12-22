using FluentAssertions;
using WaAccount.Common.Time;

namespace WaAccount.Investments.Tests.Unit;

public class WarsawTimeTests
{
    [Theory]
    [InlineData("2026-12-31T22:59:59Z", "2026-12-31")]
    [InlineData("2026-12-31T23:00:00Z", "2027-01-01")]
    [InlineData("2026-07-31T21:59:59Z", "2026-07-31")]
    [InlineData("2026-07-31T22:00:00Z", "2026-08-01")]
    public void Today_is_the_Warsaw_calendar_date_in_winter_and_summer_time(string utcNow, string expected)
    {
        WarsawTime.Today(new FixedTimeProvider(DateTimeOffset.Parse(utcNow))).Should().Be(DateOnly.Parse(expected));
    }

    [Fact]
    public void Now_is_the_Warsaw_wall_clock_time()
    {
        WarsawTime.Now(new FixedTimeProvider(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero))).Should().Be(new DateTime(2027, 1, 1, 0, 30, 0));
    }

    [Theory]
    [InlineData("2026-12-31T23:59:59", "2026-12-31T22:59:59")]
    [InlineData("2026-06-30T23:59:59", "2026-06-30T21:59:59")]
    public void ToUtc_converts_Warsaw_wall_clock_time_to_UTC(string warsawTime, string expectedUtc)
    {
        var utc = WarsawTime.ToUtc(DateTime.Parse(warsawTime));

        utc.Should().Be(DateTime.Parse(expectedUtc));
        utc.Kind.Should().Be(DateTimeKind.Utc);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
