using Ohrm.Core.Admin;
using Xunit;

namespace Ohrm.Core.Tests;

public class WorkShiftTimesTests
{
    [Theory]
    [InlineData("09:00", 9, 0)]
    [InlineData("00:00", 0, 0)]
    [InlineData("23:59", 23, 59)]
    [InlineData("17:30:00", 17, 30)]
    public void Valid_times_are_parsed(string text, int hours, int minutes)
    {
        Assert.True(WorkShiftTimes.TryParse(text, out var t));
        Assert.Equal(new TimeSpan(hours, minutes, 0), t);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("24:00")]
    [InlineData("9:61")]
    [InlineData("noon")]
    [InlineData("09-00")]
    public void Invalid_times_are_rejected(string? text)
    {
        Assert.False(WorkShiftTimes.TryParse(text, out _));
    }

    [Theory]
    [InlineData("8", 8.0)]
    [InlineData("8.50", 8.5)]
    [InlineData(" 0.25 ", 0.25)]
    [InlineData("99.99", 99.99)]
    public void Hours_per_day_parses_valid_values(string text, double expected)
    {
        Assert.True(WorkShiftTimes.TryParseHours(text, out var h));
        Assert.Equal((decimal)expected, h);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("100")]
    [InlineData("8h")]
    [InlineData("1e1")]
    public void Hours_per_day_rejects_bad_values(string? text)
    {
        Assert.False(WorkShiftTimes.TryParseHours(text, out _));
    }

    [Fact]
    public void Format_uses_hours_and_minutes_only()
    {
        Assert.Equal("07:05", WorkShiftTimes.Format(new TimeSpan(7, 5, 30)));
    }
}
