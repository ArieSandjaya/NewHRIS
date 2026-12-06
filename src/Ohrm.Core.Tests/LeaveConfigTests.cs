using Ohrm.Core.Leave;
using Xunit;

namespace Ohrm.Core.Tests;

public class LeavePeriodCalculatorTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static string Show(LeavePeriod p) => p.YmdStartDate + ".." + p.YmdEndDate;

    [Fact]
    public void One_history_row_gives_calendar_year_periods_up_to_the_end_date()
    {
        var histories = new[] { new PeriodHistory(new DateTime(2025, 3, 10, 9, 30, 0), 1, 1) };
        var periods = LeavePeriodCalculator.Generate(histories, D("2027-12-06"));
        Assert.Equal(new[] { "2025-01-01..2025-12-31", "2026-01-01..2026-12-31", "2027-01-01..2027-12-31" }, periods.Select(Show).ToArray());
    }

    [Fact]
    public void A_start_later_in_the_year_than_the_creation_date_begins_the_previous_year()
    {
        var histories = new[] { new PeriodHistory(new DateTime(2025, 3, 10), 6, 1) };
        var periods = LeavePeriodCalculator.Generate(histories, D("2026-12-06"));
        Assert.Equal("2024-06-01..2025-05-31", Show(periods[0]));
        Assert.Equal("2025-06-01..2026-05-31", Show(periods[1]));
        Assert.Equal("2026-06-01..2027-05-31", Show(periods[2]));
    }

    [Fact]
    public void A_later_history_row_cuts_the_running_period_short()
    {
        var histories = new[]
        {
            new PeriodHistory(new DateTime(2025, 3, 10), 1, 1),
            new PeriodHistory(new DateTime(2026, 5, 20), 7, 1),
        };
        var periods = LeavePeriodCalculator.Generate(histories, D("2027-12-06"));
        Assert.Equal(
            new[] { "2025-01-01..2025-12-31", "2026-01-01..2026-06-30", "2026-07-01..2027-06-30", "2027-07-01..2028-06-30" },
            periods.Select(Show).ToArray());
    }

    [Fact]
    public void No_history_is_an_error()
    {
        Assert.Throws<InvalidOperationException>(() => LeavePeriodCalculator.Generate(Array.Empty<PeriodHistory>(), D("2027-01-01")));
    }

    [Fact]
    public void Plus_one_year_overflows_like_php()
    {
        Assert.Equal(D("2025-03-01"), LeavePeriodCalculator.PhpAddYear(D("2024-02-29")));
        Assert.Equal(D("2025-06-15"), LeavePeriodCalculator.PhpAddYear(D("2024-06-15")));
        Assert.Equal(D("2023-03-01"), LeavePeriodCalculator.PhpSubYear(D("2024-02-29")));
    }

    [Fact]
    public void The_period_of_a_date_is_found_but_the_last_day_after_midnight_is_not()
    {
        var periods = new[] { new LeavePeriod(D("2026-01-01"), D("2026-12-31")), new LeavePeriod(D("2027-01-01"), D("2027-12-31")) };
        Assert.Equal("2026-01-01..2026-12-31", Show(LeavePeriodCalculator.ForDate(periods, D("2026-06-15"))!));
        Assert.Equal("2027-01-01..2027-12-31", Show(LeavePeriodCalculator.ForDate(periods, D("2027-01-01"))!));
        // end dates are midnight, so a time later on the last day is outside (a quirk of the original)
        Assert.Null(LeavePeriodCalculator.ForDate(periods, new DateTime(2027, 12, 31, 15, 0, 0)));
        Assert.Null(LeavePeriodCalculator.ForDate(periods, D("2025-12-31")));
    }

    [Theory]
    [InlineData(1, 31)]
    [InlineData(2, 28)]
    [InlineData(4, 30)]
    [InlineData(12, 31)]
    public void Days_of_a_month(int month, int last)
    {
        Assert.Equal(last, LeavePeriodCalculator.DaysOfMonth(month).Max());
    }

    [Fact]
    public void February_has_29_days_only_in_a_leap_year_and_month_13_is_invalid()
    {
        Assert.Equal(29, LeavePeriodCalculator.DaysOfMonth(2, true).Max());
        Assert.Throws<ArgumentException>(() => LeavePeriodCalculator.DaysOfMonth(13));
    }
}

public class HolidayRulesTests
{
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void Recurring_holidays_repeat_in_each_year_of_the_range_and_are_sorted_by_date_then_id()
    {
        var rows = new[]
        {
            (Id: 3, Name: "New year", Date: D("2020-01-01"), Recurring: true, Length: 0),
            (Id: 1, Name: "Christmas", Date: D("2019-12-25"), Recurring: true, Length: 0),
            (Id: 2, Name: "Company day", Date: D("2026-06-10"), Recurring: false, Length: 4),
        };
        var result = HolidayRules.Expand(rows, D("2026-01-01"), D("2027-12-31"));
        Assert.Equal(
            new[] { "2026-01-01 New year", "2026-06-10 Company day", "2026-12-25 Christmas", "2027-01-01 New year", "2027-12-25 Christmas" },
            result.Select(r => r.Date.ToString("yyyy-MM-dd") + " " + r.Name).ToArray());
    }

    [Fact]
    public void A_recurring_holiday_outside_the_range_is_dropped()
    {
        var rows = new[] { (Id: 1, Name: "Day", Date: D("2020-07-04"), Recurring: true, Length: 0) };
        Assert.Empty(HolidayRules.Expand(rows, D("2026-01-01"), D("2026-06-30")));
    }

    [Fact]
    public void Recurring_29_February_becomes_1_March_in_non_leap_years()
    {
        var rows = new[] { (Id: 1, Name: "Leap", Date: D("2020-02-29"), Recurring: true, Length: 0) };
        var result = HolidayRules.Expand(rows, D("2027-01-01"), D("2028-12-31"));
        Assert.Equal(new[] { "2027-03-01", "2028-02-29" }, result.Select(r => r.Date.ToString("yyyy-MM-dd")).ToArray());
    }

    [Theory]
    [InlineData(0, "Full Day")]
    [InlineData(4, "Half Day")]
    [InlineData(8, null)]
    public void Length_names(int length, string? name)
    {
        Assert.Equal(name, HolidayRules.LengthName(length));
    }
}

public class WorkWeekServiceTests
{
    [Fact]
    public void Indexed_model_uses_javascript_day_numbers()
    {
        var view = new WorkWeekView(0, 0, 0, 0, 4, 8, 8);
        var indexed = WorkWeekService.ToIndexed(view);
        Assert.Equal(0, indexed["1"]);
        Assert.Equal(4, indexed["5"]);
        Assert.Equal(8, indexed["6"]);
        Assert.Equal(8, indexed["0"]);
        Assert.Equal(7, indexed.Count);
    }
}
