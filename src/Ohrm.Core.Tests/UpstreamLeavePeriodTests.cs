using Ohrm.Core.Leave;
using Xunit;
namespace Ohrm.Core.Tests;
/// <summary>Cases copied from orangehrmLeavePlugin/test/Service/LeavePeriodServiceTest.php (getMaxAllowedLeavePeriodEndDateDataProvider).</summary>
public class UpstreamLeavePeriodTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("2021-11-01", "2020-02-15", "2022-12-31", 1, 1)]
    [InlineData("2022-11-01", "2020-02-15", "2023-12-31", 1, 1)]
    [InlineData("2022-11-01", "2020-02-15", "2024-01-14", 1, 15)]
    [InlineData("2022-11-01", "2020-02-15", "2024-02-27", 2, 28)]
    [InlineData("2022-11-01", "2000-02-15", "2024-02-27", 2, 28)]
    [InlineData("2100-11-01", "2022-01-02", "2101-12-30", 12, 31)]
    public void Max_allowed_leave_period_end_date(string now, string createdAt, string expected, int startMonth, int startDay)
    {
        var histories = new[] { new PeriodHistory(D(createdAt), startMonth, startDay) };
        var end = LeavePeriodCalculator.PhpAddYear(D(now));
        var periods = LeavePeriodCalculator.Generate(histories, end);
        Assert.Equal(D(expected), periods.Last().EndDate);
    }

    [Fact]
    public void List_of_dates_matches_the_upstream_test()
    {
        Assert.Equal(Enumerable.Range(1, 31).ToList(), LeavePeriodCalculator.DaysOfMonth(1).ToList());
        Assert.Equal(Enumerable.Range(1, 30).ToList(), LeavePeriodCalculator.DaysOfMonth(4).ToList());
        Assert.Equal(Enumerable.Range(1, 28).ToList(), LeavePeriodCalculator.DaysOfMonth(2).ToList());
        Assert.Equal(Enumerable.Range(1, 29).ToList(), LeavePeriodCalculator.DaysOfMonth(2, true).ToList());
        Assert.Equal(Enumerable.Range(1, 28).ToList(), LeavePeriodCalculator.DaysOfMonth(2, false).ToList());
        Assert.Throws<ArgumentException>(() => LeavePeriodCalculator.DaysOfMonth(-1));
        Assert.Throws<ArgumentException>(() => LeavePeriodCalculator.DaysOfMonth(13));
    }
}
