using WeeklyCalendar.Application;
using Xunit;

namespace WeeklyCalendar.Tests;

public sealed class BangkokCalendarTests
{
    [Theory]
    [InlineData(2026, 12, 7, 2026, 12, 7)]
    [InlineData(2026, 12, 13, 2026, 12, 7)]
    [InlineData(2027, 1, 1, 2026, 12, 28)]
    public void MondayOf_uses_bangkok_calendar_week(int year, int month, int day, int mondayYear, int mondayMonth, int mondayDay) =>
        Assert.Equal(new DateOnly(mondayYear, mondayMonth, mondayDay), BangkokCalendar.MondayOf(new DateOnly(year, month, day)));

    [Fact]
    public void Monday_midnight_in_bangkok_round_trips_via_sunday_in_utc()
    {
        var local = new DateTime(2026, 12, 7, 0, 0, 0);
        var utc = BangkokCalendar.ToUtc(local);
        Assert.Equal(new DateTime(2026, 12, 6, 17, 0, 0, DateTimeKind.Utc), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
        Assert.Equal(local, BangkokCalendar.ToLocal(utc));
    }
}
